# Asset Manager

A small asset register with filtering, paging, add/edit, and a change history.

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

## Run the backend

The API also serves the page.

From Visual Studio, open `AssetManager.sln`, set **AssetManager.Api** as the startup project, and press F5.

From a terminal, in the repository root:

```text
dotnet run --project backend/AssetManager.Api
```

Open http://localhost:5169

Swagger is available in Development at http://localhost:5169/swagger

## Run the frontend

No separate frontend step. The page is served by the API from the `frontend` folder.

## Check that it works

1. The table loads with sample assets. Previous is disabled on page 1. Next moves to page 2.
2. Choose a category, location, or status. The list returns to page 1 and shows only matching rows. The search box matches a name or an asset code.
3. Add an asset. The code must look like `AST-1099`. A duplicate code is rejected. Required fields show an error.
4. Edit an asset and change the status.
5. Click **History**. A new asset has a CREATED entry. An edit adds an UPDATED entry with the old and new values.
