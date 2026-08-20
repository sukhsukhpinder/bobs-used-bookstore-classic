using BobsBookstoreClassic.Data;
using Bookstore.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NLog;
using NLog.Extensions.Logging;
using System.Threading.Tasks;

namespace Bookstore.Web
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = Microsoft.AspNetCore.Builder.WebApplication.CreateBuilder(args);

            // Initialize BookstoreConfiguration from appsettings.json
            BookstoreConfiguration.Initialize(builder.Configuration);

            // Configure NLog
            LoggingSetup.ConfigureLogging();
            builder.Logging.ClearProviders();
            builder.Logging.AddNLog();

            // Fetch AWS SSM parameter store settings if configured
            await ConfigurationSetup.ConfigureConfigurationAsync();

            // MVC with Views
            builder.Services.AddControllersWithViews();

            // Register application services (DI)
            DependencyInjectionSetup.RegisterServices(builder.Services, builder.Configuration);

            // Configure authentication
            AuthenticationSetup.ConfigureAuthentication(builder.Services, builder.Configuration);

            var app = builder.Build();

            // Seed database
            using (var scope = app.Services.CreateScope())
            {
                await BookstoreDbInitializer.SeedAsync(scope.ServiceProvider);
            }

            // Middleware pipeline
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Admin/Error/Index");
            }

            app.UseStaticFiles();
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();

            // Local authentication middleware (used when not integrating with Cognito)
            if (BookstoreConfiguration.GetSetting("Services/Authentication") != "aws")
            {
                app.UseMiddleware<Helpers.LocalAuthenticationMiddleware>();
            }

            // Areas route (Admin area)
            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

            // Default route
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
