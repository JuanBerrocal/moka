
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.AspNetCore.Authorization;
using Moka.Data;

namespace Moka.Tests.Infrastructure
{
    public class CustomWebApplicationFactory
        : WebApplicationFactory<Program>
    {
        private readonly bool _requireAuthentication;
        public CustomWebApplicationFactory(bool requireAuthentication = false)
        {
            _requireAuthentication = requireAuthentication;
        }

        protected override void ConfigureWebHost(
            IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureAppConfiguration((context, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:Key"] = "TestOnly_Secure_Key_123456789012345678901234",
                    ["Jwt:Issuer"] = "Moka.Tests",
                    ["Jwt:Audience"] = "Moka.Tests"
                });
            });

            builder.ConfigureServices(services =>
            {
                // Remove the production SQL Server configuration.
                services.RemoveAll<MokaDbContext>();
                services.RemoveAll<DbContextOptions<MokaDbContext>>();
                
                // Create a shared SQLite in-memory connection.
                services.AddSingleton<SqliteConnection>(_ =>
                {
                    var connection = new SqliteConnection(
                        "Data Source=:memory:");

                    connection.Open();

                    return connection;
                });

                // Register MokaDbContext with SQLite.
                services.AddDbContext<MokaDbContext>(
                    (serviceProvider, options) =>
                    {
                        var connection = serviceProvider
                            .GetRequiredService<SqliteConnection>();

                        options.UseSqlite(connection);
                    });
                
                if (_requireAuthentication)
                {
                    services.AddAuthorization(options =>
                    {
                        options.FallbackPolicy =
                            new AuthorizationPolicyBuilder()
                                .RequireAuthenticatedUser()
                                .Build();
                    });
                }
            });
        }

        public async Task InitializeDatabaseAsync()
        {
            await using var scope = Services.CreateAsyncScope();

            var context = scope.ServiceProvider
                .GetRequiredService<MokaDbContext>();

            await context.Database.EnsureCreatedAsync();
        }
    }
}
