using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace ReportsPortal.Infrastructure.Data;

public static class ConnectionStringFactory
{
    /// <summary>
    /// Builds the connection string with MySqlConnectionStringBuilder so special characters
    /// in the password are escaped correctly. The password comes from the DB_PASSWORD
    /// environment variable or the Db:Password configuration key (User Secrets in development);
    /// it must never appear in appsettings.json or source control.
    /// </summary>
    public static string Build(IConfiguration configuration)
    {
        var password = Environment.GetEnvironmentVariable("DB_PASSWORD")
                       ?? configuration["Db:Password"]
                       ?? throw new InvalidOperationException(
                           "Database password not found. Set the DB_PASSWORD environment variable " +
                           "or the Db:Password user secret.");

        var builder = new MySqlConnectionStringBuilder
        {
            Server = configuration["Db:Host"] ?? "localhost",
            Port = uint.TryParse(configuration["Db:Port"], out var port) ? port : 3306,
            Database = configuration["Db:Database"] ?? "jmcp",
            UserID = configuration["Db:User"] ?? "jmcpUser",
            Password = password,
            CharacterSet = "utf8mb4"
        };
        return builder.ConnectionString;
    }
}
