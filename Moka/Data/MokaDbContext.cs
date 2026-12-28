using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Moka.Models;

namespace Moka.Data
{
    public class MokaDbContext : IdentityDbContext<ApplicationUser>
    {

        public DbSet<Store> Stores => Set<Store>();
        public DbSet<Machine> Machines => Set<Machine>();
        public DbSet<Transaction> Transactions => Set<Transaction>();
        public DbSet<TransactionLine> TransactionLines => Set<TransactionLine>();

        public MokaDbContext(DbContextOptions<MokaDbContext> options) : base(options)
        {

        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Store>().HasIndex(s => s.SapCode);

            modelBuilder.Entity<Machine>()
                .HasOne(t => t.Store)
                .WithMany()
                .HasForeignKey(t => t.StoreId)
                .OnDelete(DeleteBehavior.Restrict);

            // RowVersion configuration for both SQL Server and SQLite
            var rowVersion = modelBuilder.Entity<Machine>().Property(m => m.RowVersion);

            if (Database.IsSqlServer())
            {
                rowVersion.IsRowVersion();
            }
            else if (Database.IsSqlite())
            {
                rowVersion
                    .IsConcurrencyToken()
                    .ValueGeneratedNever();
            }

            modelBuilder.Entity<Transaction>()
                .HasOne(t => t.Origin)
                .WithMany()
                .HasForeignKey(t => t.OriginId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Transaction>()
                .HasOne(t => t.Destination)
                .WithMany()
                .HasForeignKey(t => t.DestinationId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TransactionLine>()
                .HasOne(tl => tl.Transaction)
                .WithMany(t => t.TransactionLines)
                .HasForeignKey(tl => tl.TransactionId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<TransactionLine>()
                .HasOne(tl => tl.Machine)
                .WithMany()
                .HasForeignKey(tl => tl.MachineId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TransactionLine>()
                .HasKey(tl => new { tl.TransactionId, tl.LineId });
        }
        private void UpdateSqliteMachineRowVersions()
        {
            if (!Database.IsSqlite())
                return;

            var entries = ChangeTracker.Entries<Machine>()
                .Where(e =>
                    e.State == EntityState.Added ||
                    e.State == EntityState.Modified);

            foreach (var entry in entries)
            {
                entry.Entity.RowVersion = Guid.NewGuid().ToByteArray();
            }
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            UpdateSqliteMachineRowVersions();

            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(
            bool acceptAllChangesOnSuccess,
            CancellationToken cancellationToken = default)
        {
            UpdateSqliteMachineRowVersions();

            return base.SaveChangesAsync(
                acceptAllChangesOnSuccess,
                cancellationToken);
        }
    }
}
