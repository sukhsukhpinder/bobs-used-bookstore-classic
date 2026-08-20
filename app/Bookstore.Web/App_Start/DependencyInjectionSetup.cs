using Amazon.Rekognition;
using Amazon.S3;
using BobsBookstoreClassic.Data;
using Bookstore.Data;
using Bookstore.Data.FileServices;
using Bookstore.Data.ImageResizeService;
using Bookstore.Data.ImageValidationServices;
using Bookstore.Data.Repositories;
using Bookstore.Domain;
using Bookstore.Domain.Addresses;
using Bookstore.Domain.Books;
using Bookstore.Domain.Carts;
using Bookstore.Domain.Customers;
using Bookstore.Domain.Offers;
using Bookstore.Domain.Orders;
using Bookstore.Domain.ReferenceData;
using Bookstore.Web.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.IO;
using System.Reflection;

namespace Bookstore.Web
{
    public static class DependencyInjectionSetup
    {
        public static void RegisterServices(IServiceCollection services, IConfiguration configuration)
        {
            // Register domain services
            services.AddTransient<IBookService, BookService>();
            services.AddTransient<IOrderService, OrderService>();
            services.AddTransient<IReferenceDataService, ReferenceDataService>();
            services.AddTransient<IOfferService, OfferService>();
            services.AddTransient<ICustomerService, CustomerService>();
            services.AddTransient<IAddressService, AddressService>();
            services.AddTransient<IShoppingCartService, ShoppingCartService>();
            services.AddTransient<IImageResizeService, ImageResizeService>();

            // Register repositories
            services.AddTransient<ICustomerRepository, CustomerRepository>();
            services.AddTransient<IAddressRepository, AddressRepository>();
            services.AddTransient<IBookRepository, BookRepository>();
            services.AddTransient<IOfferRepository, OfferRepository>();
            services.AddTransient<IShoppingCartRepository, ShoppingCartRepository>();
            services.AddTransient<IOrderRepository, OrderRepository>();
            services.AddTransient<IReferenceDataRepository, ReferenceDataRepository>();

            // Register PaginatedList as open generic
            services.AddTransient(typeof(IPaginatedList<>), typeof(PaginatedList<>));

            // Register DbContext (scoped per request)
            var connectionString = BookstoreConfiguration.GetConnectionString("BookstoreDatabaseConnection");
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));

            // File service
            if (BookstoreConfiguration.GetSetting("Services/FileService") == "aws")
            {
                services.AddTransient<IAmazonS3, AmazonS3Client>();
                services.AddTransient<IFileService, S3FileService>();
            }
            else
            {
                // Use the wwwroot/Content directory for local file storage
                var webRootPath = Path.Combine(
                    Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? string.Empty,
                    "wwwroot", "Content");
                services.AddSingleton<IFileService>(new LocalFileService(webRootPath));
            }

            // Image validation service
            if (BookstoreConfiguration.GetSetting("Services/ImageValidationService") == "aws")
            {
                services.AddTransient<IAmazonRekognition, AmazonRekognitionClient>();
                services.AddTransient<IImageValidationService, RekognitionImageValidationService>();
            }
            else
            {
                services.AddTransient<IImageValidationService, LocalImageValidationService>();
            }

            // Local auth middleware is registered as scoped (IMiddleware) so it can inject scoped services
            if (BookstoreConfiguration.GetSetting("Services/Authentication") != "aws")
            {
                services.AddScoped<LocalAuthenticationMiddleware>();
            }
        }
    }
}
