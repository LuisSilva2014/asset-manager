# Asset Manager

A small asset register with filtering, paging, add/edit, and a change history.

## Request path

The page is a single-page app. It calls the web API on the same host. **AssetManager.Api** serves the page and the `/assets` routes.

```mermaid
flowchart LR
    page["index.html"] --> api["assetsApp.api"]
    api --> controller["AssetsController"]
    controller --> service["AssetService"]
    service --> repo["AssetRepository"]
    repo --> db["SQL Server"]
    db --> page
```

The request goes page, `assetsApp.api`, `AssetsController`, `AssetService`, `AssetRepository`, SQL Server. JSON comes back to the script that draws the table.

## Prerequisites

- Windows 11
- Visual Studio 2022 or later, with the ASP.NET and web development workload
- .NET 10 SDK
- SQL Server LocalDB (`MSSQLLocalDB`, installed with Visual Studio)

## Database

1. Open **View → SQL Server Object Explorer**.
2. Expand `(localdb)\MSSQLLocalDB`.
3. Right-click the instance and choose **New Query**.
4. Open `backend/AssetManager.Infrastructure/Database/001_create_asset_manager.sql` and execute it.

The script creates the `AssetManager` database, tables, and sample rows. Running it again is safe.

You can also execute it from a terminal when `sqlcmd` can see LocalDB:

```text
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i backend/AssetManager.Infrastructure/Database/001_create_asset_manager.sql
```

If that command cannot find the instance, use the Visual Studio query window above.

## Connection string

`backend/AssetManager.Api/appsettings.json` points at LocalDB:

```text
Server=(localdb)\MSSQLLocalDB;Database=AssetManager;Trusted_Connection=True;TrustServerCertificate=True
```

Audit entries are stored as `demo.user`. Change `Audit:ChangedBy` in the same file if you want a different name.

## Run it from Visual Studio

The page and the API are one app. **AssetManager.Api** is the project you start. Visual Studio hosts it, then the browser opens the site root, and that root is `frontend/index.html`.

1. Open `AssetManager.sln`.
2. Right-click **AssetManager.Api** and choose **Set as Startup Project**.
3. Press F5.

F5 reads `backend/AssetManager.Api/Properties/launchSettings.json`. The `http` profile starts the project at http://localhost:5169 and opens the browser at that address. The same process starts from a terminal with `dotnet run --project backend/AssetManager.Api`; you then open http://localhost:5169 yourself.

`Program.Main` in `backend/AssetManager.Api/Program.cs` is what makes the asset page the first page of that site:

- The API content folder is `backend/AssetManager.Api`.
- The code steps up two folders, from that folder to the repository `frontend` folder.
- `UseDefaultFiles` answers a request for `/` with `index.html` from that folder. That is why http://localhost:5169/ is the asset register, and why the page is the main screen of the running app.
- `UseStaticFiles` serves the rest of `frontend` on the same site: `/css/site.css`, `/js/assetsApp.js`, and the other scripts.
- `MapControllers` answers `/assets` on that same address. The page calls those paths, so the table is filled by the API that just served the page.

Open the site from the address Visual Studio launches. Double-clicking `frontend/index.html` loads the file from disk and skips this host, so the page cannot reach `/assets`.

## Swagger UI in Development

Swagger UI is on only when the API runs as Development. Both profiles in `backend/AssetManager.Api/Properties/launchSettings.json` set `ASPNETCORE_ENVIRONMENT` to `Development`. `Program.Main` then calls `UseSwagger` and `UseSwaggerUI`.

- **http** opens the asset page at http://localhost:5169
- **swagger** opens http://localhost:5169/swagger

In Visual Studio, pick the profile next to the start button. From a terminal, `dotnet run --project backend/AssetManager.Api --launch-profile http` opens the page. Use `--launch-profile swagger` for Swagger UI.

With the app running, open http://localhost:5169/swagger

The same document as JSON is at http://localhost:5169/swagger/v1/swagger.json

`backend/AssetManager.Api/AssetManager.http` is the other way to call the API. Open that file in Visual Studio and use **Send Request** above a line. Those requests work from the editor and do not need the Swagger page.

## How the page calls the API

Every call is in `frontend/js/assetsApp.api.js`. The other scripts do not call `fetch` themselves.

| JavaScript | Request |
| --- | --- |
| `assetsApp.api.getAll(query)` | `GET /assets` |
| `assetsApp.api.post(asset)` | `POST /assets` |
| `assetsApp.api.update(id, asset)` | `PUT /assets/{id}` |
| `assetsApp.api.getAudit(id)` | `GET /assets/{id}/audit` |

`assetsApp.list` loads the table with `getAll`. `assetsApp.form` saves with `post` or `update`, and opens history with `getAudit`.

## Tests

`AssetManager.Tests` uses xUnit and Moq against `AssetService`. These tests do not need the database.

From the repository root, run:

```text
dotnet test backend/AssetManager.Tests
```

In Visual Studio, open **Test Explorer** and run the tests in that project.

## Check that it works

1. The table loads with sample assets. Page size starts at 10. Choosing 15 reloads the first page with 15 rows. Previous is disabled on page 1. Next moves to the next page.
2. Choose a category, location, or status. The list returns to page 1 and shows only matching rows. The search box matches a name or an asset code.
3. Add an asset. The code must look like `AST-1099`. A duplicate code is rejected. Required fields show an error.
4. Edit an asset and change the status.
5. Click **History**. A new asset has a CREATED entry. An edit adds an UPDATED entry with the old and new values.
