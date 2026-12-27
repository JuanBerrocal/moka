
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moka.Data;

namespace Moka.Tests.Infrastructure
{
    public sealed class SqlServerTestDatabase
    {
        private const string ExpectedDatabase = "Moka_IntegrationTests";

        private readonly DbContextOptions<MokaDbContext> _options;

        private SqlServerTestDatabase(
            DbContextOptions<MokaDbContext> options)
        {
            _options = options;
        }

        public static async Task<SqlServerTestDatabase> CreateAsync(
            CancellationToken cancellationToken = default)
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false)
                .Build();

            var connectionString =
                configuration.GetConnectionString("MokaIntegrationTests")
                ?? throw new InvalidOperationException(
                    "MokaIntegrationTests connection string not found.");

            var sqlBuilder = new SqlConnectionStringBuilder(
                connectionString);

            // Safety check before connecting.
            if (sqlBuilder.InitialCatalog != ExpectedDatabase)
            {
                throw new InvalidOperationException(
                    $"Integration tests can only run against {ExpectedDatabase}.");
            }

            var options = new DbContextOptionsBuilder<MokaDbContext>()
                .UseSqlServer(connectionString)
                .Options;

            await using var context = new MokaDbContext(options);

            // Verify the actual database after connecting.
            await context.Database.OpenConnectionAsync(cancellationToken);

            try
            {
                await using var command =
                    context.Database.GetDbConnection().CreateCommand();

                command.CommandText = "SELECT DB_NAME();";

                var actualDatabase =
                    await command.ExecuteScalarAsync(cancellationToken);

                if (!string.Equals(
                    actualDatabase?.ToString(),
                    ExpectedDatabase,
                    StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        "Connected to an unexpected database. " +
                        "Integration tests aborted.");
                }
            }
            finally
            {
                await context.Database.CloseConnectionAsync();
            }

            // Apply existing EF Core migrations.
            await context.Database.MigrateAsync(cancellationToken);

            return new SqlServerTestDatabase(options);
        }

        public MokaDbContext CreateContext()
        {
            return new MokaDbContext(_options);
        }
    }
}
