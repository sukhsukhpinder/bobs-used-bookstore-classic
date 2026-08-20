# Migration Summary: .NET Framework 4.8 → .NET 10

## Build Status
**`dotnet build BobsBookstoreClassic.sln` → Build succeeded. 0 Error(s).**

All four projects build cleanly targeting the following frameworks:
- `Bookstore.Web` → `net10.0`
- `Bookstore.Data` → `net10.0`
- `Bookstore.Domain` → `netstandard2.0`
- `Bookstore.Common` → `netstandard2.0`
- `Bookstore.Cdk` → unchanged (CDK project, not part of web migration)

## Changes Made

### Project Files
- **Bookstore.Web.csproj**: Rewritten as SDK-style (`Microsoft.NET.Sdk.Web`, `net10.0`). Removed all legacy MSBuild XML, `packages.config` references, HintPath references, and legacy NuGet imports. Added modern package references. Excluded legacy files (`Global.asax.cs`, `Startup.cs`, `BundleConfig.cs`, `RouteConfig.cs`, `FilterConfig.cs`, `AdminAreaRegistration.cs`, legacy Web.config files).
- **Bookstore.Data.csproj**: Changed target to `net10.0` (required for EF Core 9.x which dropped netstandard2.0). Replaced `EntityFramework 6.5.1` with `Microsoft.EntityFrameworkCore.SqlServer 9.0.0`. Removed `System.Configuration.ConfigurationManager` and `System.Data.DataSetExtensions` dependencies. Upgraded `Magick.NET-Q8-AnyCPU` to `14.16.0` to resolve NU190x vulnerability advisories.
- **Bookstore.Domain.csproj**: Added `GenerateAssemblyInfo=false` to resolve CS0579 duplicate attribute errors from the existing `Properties/AssemblyInfo.cs`.

### Data Layer (Bookstore.Data)
- **ApplicationDbContext.cs**: Migrated from EF6 (`System.Data.Entity`) to EF Core (`Microsoft.EntityFrameworkCore`). Updated `DbContext` constructor to use `DbContextOptions<ApplicationDbContext>`. Updated `OnModelCreating` to use EF Core Fluent API: `HasRequired/WillCascadeOnDelete` → `HasOne/OnDelete(DeleteBehavior.NoAction)`, `HasDatabaseGeneratedOption` → `ValueGeneratedOnAdd()`, removed `PluralizingTableNameConvention` (EF Core doesn't pluralize by default).
- **BookstoreConfiguration.cs**: Removed `System.Configuration.ConfigurationManager` dependency. Added `Initialize(IConfiguration)` static method that reads from ASP.NET Core `IConfiguration`. Preserved the existing static `GetSetting`/`AddSetting`/`GetConnectionString` API so all call sites remain unchanged. Keys are no longer missing on startup (returns `string.Empty` instead of throwing `KeyNotFoundException`).
- **BookstoreDbInitializer.cs**: Replaced EF6 `DropCreateDatabaseIfModelChanges<T>` pattern with a static async `SeedAsync(IServiceProvider)` method. Uses `EnsureCreatedAsync()` and checks for existing data before seeding. Called from `Program.cs` at startup.
- **PaginatedList.cs**: Replaced `System.Data.Entity.DbExtensions` with `Microsoft.EntityFrameworkCore` for `CountAsync()` and `ToListAsync()`.
- **All Repositories**: Replaced `System.Data.Entity` with `Microsoft.EntityFrameworkCore`. Fixed nested `Include(x => x.OrderItems.Select(y => y.Book))` EF6 syntax to EF Core `ThenInclude()` chains. Replaced `await Task.Run(() => dbContext.Set.Add(entity))` with `await dbContext.Set.AddAsync(entity)`. Removed erroneous `using Amazon.Auth.AccessControlPolicy` from `OfferRepository`. Statistics queries refactored to separate `CountAsync` calls (avoids EF Core GroupBy translation issues).

### Web Infrastructure (Bookstore.Web)
- **Program.cs (new)**: Created as the ASP.NET Core entry point replacing `Global.asax` + OWIN `Startup.cs`. Initializes `BookstoreConfiguration` from `IConfiguration`, configures NLog, calls `ConfigurationSetup.ConfigureConfigurationAsync()` for AWS SSM fetching, registers MVC + DI + Auth, seeds the database, and configures the middleware pipeline (static files, routing, authentication, authorization, local auth middleware, area routing, default routing).
- **appsettings.json / appsettings.Development.json (new)**: Created from `Web.config` settings. Uses `AppSettings` section with original key names (including `/` separators) for compatibility with the existing `BookstoreConfiguration` static API.

### App_Start Rewrites
- **DependencyInjectionSetup.cs**: Replaced Autofac/OWIN (`IAppBuilder`, `ContainerBuilder`, `AutofacDependencyResolver`) with Microsoft built-in DI (`IServiceCollection`). All services registered as `AddTransient`. `ApplicationDbContext` registered via `AddDbContext`. `LocalAuthenticationMiddleware` registered as `AddScoped` (supports scoped service injection via `IMiddleware`). File/image services remain conditional on `BookstoreConfiguration` settings.
- **AuthenticationSetup.cs**: Replaced OWIN `UseCookieAuthentication` / `UseOpenIdConnectAuthentication` with ASP.NET Core `AddAuthentication().AddCookie().AddOpenIdConnect()`. Cognito OpenIdConnect events (`OnRedirectToIdentityProvider`, `OnTokenValidated`) migrated to ASP.NET Core equivalents.
- **LoggingSetup.cs**: Updated NLog configuration to use `AddRuleForAllLevels()` (NLog 5.x API). NLog is now integrated with `Microsoft.Extensions.Logging` via `NLog.Extensions.Logging` package.
- **ConfigurationSetup.cs**: Converted from synchronous to async (`Task ConfigureConfigurationAsync()`). Uses AWS SDK async APIs (`GetParameterAsync`, `GetParametersByPathAsync`).
- **BundleConfig.cs / RouteConfig.cs / FilterConfig.cs**: Excluded from compilation (no longer needed; routing done in `Program.cs`, bundling removed, filters registered via attributes/`AddControllersWithViews`).

### Helpers
- **LocalAuthenticationMiddleware.cs**: Converted from OWIN (`OwinMiddleware`, `IOwinContext`) to ASP.NET Core `IMiddleware`. Uses `HttpContext` directly. Cookie handling updated from `HttpCookie` to `Response.Cookies.Append/Delete`. User principal set via `context.User = principal`.
- **HttpContextExtensions.cs**: Updated from `HttpContextBase` (System.Web) to `HttpContext` (Microsoft.AspNetCore.Http). Cookie handling updated to ASP.NET Core cookie API.
- **IOwinRequestExtensions.cs**: Emptied (OWIN request extensions no longer needed; redirect URI handled in `AuthenticationSetup.cs`).
- **MvcHelpers.cs**: Updated `GetSelectListForEnum<T>` from `HtmlHelper` (System.Web.Mvc) to `IHtmlHelper` (Microsoft.AspNetCore.Mvc.Rendering).
- **MaxFileSizeAttribute.cs / ImageTypesAttribute.cs**: Updated from `HttpPostedFileBase` (System.Web) to `IFormFile` (Microsoft.AspNetCore.Http). Updated `ContentLength` → `Length` and `FileName` usage.
- **ControllerExtensions.cs**: Updated from `System.Web.Mvc.Controller` to `Microsoft.AspNetCore.Mvc.Controller`.

### Controllers
All controllers migrated from `System.Web.Mvc` to `Microsoft.AspNetCore.Mvc`:
- `ActionResult` return types updated to `IActionResult`
- `[AllowAnonymous]` / `[Authorize]` moved to `Microsoft.AspNetCore.Authorization`
- `HttpPostedFileBase` usage in `InventoryController` updated to `IFormFile` with `OpenReadStream()`

### Admin Area
- **AdminAreaRegistration.cs**: Excluded from compilation. Area registration replaced by `[Area("Admin")]` attribute on `AdminAreaControllerBase` and area route in `Program.cs`.
- **AdminAreaControllerBase.cs**: Updated to use `Microsoft.AspNetCore.Authorization` and `Microsoft.AspNetCore.Mvc`, added `[Area("Admin")]` attribute.
- **All Admin Controllers**: Migrated to ASP.NET Core MVC.

### Models
- **ResaleCreateViewModel.cs, AddressCreateUpdateViewModel.cs, InventoryIndexViewModel.cs, OfferIndexViewModel.cs, ReferenceDataCreateViewModel.cs**: Updated `using System.Web.Mvc` → `using Microsoft.AspNetCore.Mvc.Rendering` for `SelectListItem`.
- **InventoryCreateUpdateViewModel.cs**: Updated `HttpPostedFileBase` → `IFormFile` (Microsoft.AspNetCore.Http).
- **ErrorViewModel.cs**: Namespace corrected to `Bookstore.Web.ViewModel` (to match the existing `Views/Shared/Error.cshtml` model declaration).

### Views
- **Views/_ViewImports.cshtml**: Updated to include `Microsoft.AspNetCore.Mvc.Rendering` and `Microsoft.AspNetCore.Routing` namespaces.
- **Areas/Admin/Views/_ViewImports.cshtml (new)**: Created for Admin area views with all required namespaces.
- **Areas/Admin/Views/Orders/Index.cshtml**: Replaced `@Html.EnumDropDownListFor(...)` (unsupported for nullable enums) with `<select asp-for="..." asp-items="Html.GetEnumSelectList<...>()">` tag helper.
- **Areas/Admin/Views/Offers/Index.cshtml**: Same fix as Orders.

## Remaining Warnings
- **NU1901 (low severity)**: `Amazon.CDK.Lib 2.188.0` in `Bookstore.Cdk` — this is the CDK deployment project, unrelated to the web application migration. Upgrading CDK requires careful testing of infrastructure stacks and is out of scope for this migration pass.

## Next Steps
- **AWS SSM / Cognito integration testing**: The `ConfigurationSetup.cs` async SSM calls and `AuthenticationSetup.cs` Cognito OIDC flow require end-to-end testing with real AWS credentials.
- **EF Core migrations**: The database schema has not changed (same tables/columns), but EF Core migrations should be generated and applied: `dotnet ef migrations add InitialCreate --project app/Bookstore.Data --startup-project app/Bookstore.Web`.
- **Static files**: The `Content/` and `Scripts/` directories are served from their current locations. For production, consider moving to `wwwroot/` per ASP.NET Core convention.
- **LocalFileService path**: Defaults to `{bin}/wwwroot/Content` — validate this path resolves correctly in the deployed environment.
- **Bookstore.Cdk NU1901**: Update `Amazon.CDK.Lib` to a non-vulnerable version when CDK stacks are re-deployed.
- **ILLink descriptors**: `ILLink/ILLink.Descriptors.LibraryBuild.xml` is still present; review if still applicable for .NET 10 publish trimming.
