
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moka.Data;

namespace Moka.Tests.Infrastructure
{
    public sealed class TestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly DbContextOptions<MokaDbContext> _options;

        private TestDatabase(
            SqliteConnection connection,
            DbContextOptions<MokaDbContext> options)
        {
            _connection = connection;
            _options = options;
        }

        public static async Task<TestDatabase> CreateAsync()
        {
            // Create an in-memory SQLite database.
            var connection = new SqliteConnection("Data Source=:memory:");

            // Keep the connection open while the tests use the database.
            await connection.OpenAsync();

            // Configure MokaDbContext to use SQLite.
            var options = new DbContextOptionsBuilder<MokaDbContext>()
                .UseSqlite(connection)
                .Options;

            var database = new TestDatabase(connection, options);

            // Create the database schema using MokaDbContext.
            await using var context = database.CreateContext();
            await context.Database.EnsureCreatedAsync();

            return database;
        }

        public MokaDbContext CreateContext()
        {
            return new MokaDbContext(_options);
        }

        public async ValueTask DisposeAsync()
        {
            await _connection.DisposeAsync();
        }
    }
}
