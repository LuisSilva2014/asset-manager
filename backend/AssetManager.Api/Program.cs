using System.IO;
using AssetManager.Application;
using AssetManager.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Swashbuckle.AspNetCore;

namespace AssetManager.Api
{
    public class Program
    {
        public static void Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllers();
            builder.Services.AddSwaggerGen();

            string connectionString = builder.Configuration.GetConnectionString("AssetManager");
            string changedBy = builder.Configuration["Audit:ChangedBy"];

            // DI registration. AssetsController receives AssetService. AssetService receives the repository.
            builder.Services.AddScoped<IAssetRepository>(provider => new AssetRepository(connectionString));
            builder.Services.AddScoped<AssetService>(provider => new AssetService(
                provider.GetRequiredService<IAssetRepository>(),
                changedBy));

            WebApplication app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            // Content root is backend/AssetManager.Api. Two folders up is frontend/.
            string frontendPath = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", "..", "frontend"));
            PhysicalFileProvider frontendFiles = new PhysicalFileProvider(frontendPath);

            // http://localhost:5169/ serves frontend/index.html.
            app.UseDefaultFiles(new DefaultFilesOptions
            {
                FileProvider = frontendFiles
            });
            // Same host serves /css and /js. The page then calls /assets here.
            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = frontendFiles
            });

            app.MapControllers();
            app.Run();
        }
    }
}
