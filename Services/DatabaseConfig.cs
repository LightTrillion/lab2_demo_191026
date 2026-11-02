using System;
using System.Collections.Generic;
using System.Configuration;

namespace lab2_demo_191026.Services
{
    /// <summary>
    /// Централизованный доступ к строке подключения из App.config.
    /// </summary>
    public static class DatabaseConfig
    {
        private const string ConnectionStringName = "DefaultConnection";

        public static string ConnectionString
        {
            get
            {
                ConnectionStringSettings settings =
                    ConfigurationManager.ConnectionStrings[ConnectionStringName];

                if (settings == null || string.IsNullOrWhiteSpace(settings.ConnectionString))
                {
                    throw new InvalidOperationException(
                        "В App.config не найдена строка подключения \"" + ConnectionStringName + "\".");
                }

                return settings.ConnectionString;
            }
        }
    }
}
