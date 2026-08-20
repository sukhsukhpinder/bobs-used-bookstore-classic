using System;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;

namespace BobsBookstoreClassic.Data
{
    public sealed class BookstoreConfiguration
    {
        private static readonly Lazy<BookstoreConfiguration> Lazy = new Lazy<BookstoreConfiguration>(() => new BookstoreConfiguration());

        private static BookstoreConfiguration Instance => Lazy.Value;

        private readonly Dictionary<string, string> _appSettings = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _connectionStrings = new Dictionary<string, string>();

        private BookstoreConfiguration() { }

        /// <summary>
        /// Initializes BookstoreConfiguration from the ASP.NET Core IConfiguration.
        /// Call this once at startup (before services are built) passing builder.Configuration.
        /// </summary>
        public static void Initialize(IConfiguration configuration)
        {
            // Load AppSettings section
            var appSection = configuration.GetSection("AppSettings");
            foreach (var item in appSection.GetChildren())
            {
                Instance._appSettings[item.Key] = item.Value ?? string.Empty;

                // Allow environment variable overrides using the same key
                var envVal = Environment.GetEnvironmentVariable(item.Key);
                if (envVal != null)
                {
                    Instance._appSettings[item.Key] = envVal;
                }
            }

            // Load ConnectionStrings section
            var connSection = configuration.GetSection("ConnectionStrings");
            foreach (var item in connSection.GetChildren())
            {
                Instance._connectionStrings[item.Key] = item.Value ?? string.Empty;
            }
        }

        public static void AddSetting(string key, string value)
        {
            Instance._appSettings[key] = value;
        }

        public static string GetSetting(string key)
        {
            if (Instance._appSettings.TryGetValue(key, out var value))
                return value;
            return string.Empty;
        }

        public static T GetSetting<T>(string key)
        {
            var value = GetSetting(key);
            return (T)Convert.ChangeType(value, typeof(T));
        }

        public static void AddConnectionString(string key, string value)
        {
            Instance._connectionStrings[key] = value;
        }

        public static string GetConnectionString(string key)
        {
            if (Instance._connectionStrings.TryGetValue(key, out var value))
                return value;
            return string.Empty;
        }
    }
}
