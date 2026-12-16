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

            string frontendPath = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", "..", "frontend"));
            PhysicalFileProvider frontendFiles = new PhysicalFileProvider(frontendPath);

            app.UseDefaultFiles(new DefaultFilesOptions
            {
                FileProvider = frontendFiles
            });
            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = frontendFiles
            });

            app.MapControllers();
            app.Run();
        }
    }
}
