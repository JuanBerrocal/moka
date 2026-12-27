using Microsoft.EntityFrameworkCore;
using Moka.Models;
using Moka.Tests.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace moka.Tests.Services
{
    public class MachineConcurrencyTests
    {

        [Fact]
        public async Task SaveChangesAsync_NewMachine_GeneratesRowVersion()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store
            {
                Name = "Test Store"
            };

            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var machine = new Machine
            {
                Model = "Test Machine",
                StoreId = store.Id,
                RowVersion = null!
            };

            context.Machines.Add(machine);

            // Act
            await context.SaveChangesAsync();

            // Assert
            Assert.NotNull(machine.RowVersion);
            Assert.NotEmpty(machine.RowVersion);
        }

        [Fact]
        public async Task SaveChangesAsync_UpdatedMachine_ChangesRowVersion()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Test Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var machine = new Machine
            {
                Model = "Test Machine",
                StoreId = store.Id,
                RowVersion = null!
            };

            context.Machines.Add(machine);
            await context.SaveChangesAsync();

            var originalRowVersion = machine.RowVersion.ToArray();

            // Act
            machine.Model = "Updated Machine";
            await context.SaveChangesAsync();

            // Assert
            Assert.NotEqual(originalRowVersion, machine.RowVersion);
        }

        [Fact]
        public async Task SaveChangesAsync_ConcurrentUpdates_ThrowsConcurrencyException()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();

            await using var setupContext = database.CreateContext();

            var store = new Store { Name = "Test Store" };
            setupContext.Stores.Add(store);
            await setupContext.SaveChangesAsync();

            var machine = new Machine
            {
                Model = "Test Machine",
                StoreId = store.Id,
                RowVersion = null!
            };

            setupContext.Machines.Add(machine);
            await setupContext.SaveChangesAsync();

            var machineId = machine.Id;

            await using var contextA = database.CreateContext();
            await using var contextB = database.CreateContext();

            // Both contexts load the same machine and version.
            var machineA = await contextA.Machines.FindAsync(machineId);
            var machineB = await contextB.Machines.FindAsync(machineId);

            // Act: Context A saves successfully.
            machineA!.StoreId = store.Id;
            machineA.Model = "Updated by A";

            await contextA.SaveChangesAsync();

            // Context B attempts to save its outdated version.
            machineB!.Model = "Updated by B";

            // Assert
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
                () => contextB.SaveChangesAsync());
        }

        [Fact]
        public async Task SaveChangesAsync_ConcurrentDeletes_ThrowsConcurrencyException()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();

            await using var setupContext = database.CreateContext();

            var store = new Store { Name = "Test Store" };
            setupContext.Stores.Add(store);
            await setupContext.SaveChangesAsync();

            var machine = new Machine
            {
                Model = "Test Machine",
                StoreId = store.Id,
                RowVersion = null!
            };

            setupContext.Machines.Add(machine);
            await setupContext.SaveChangesAsync();

            var machineId = machine.Id;

            await using var contextA = database.CreateContext();
            await using var contextB = database.CreateContext();

            var machineA = await contextA.Machines.FindAsync(machineId);
            var machineB = await contextB.Machines.FindAsync(machineId);

            // Act: Context A deletes the machine.
            contextA.Machines.Remove(machineA!);
            await contextA.SaveChangesAsync();

            // Context B attempts to delete the same machine.
            contextB.Machines.Remove(machineB!);

            // Assert
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
                () => contextB.SaveChangesAsync());
        }

        [Fact]
        public async Task SaveChangesAsync_UpdateWithLatestRowVersion_Succeeds()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();

            await using var setupContext = database.CreateContext();

            var store = new Store { Name = "Test Store" };
            setupContext.Stores.Add(store);
            await setupContext.SaveChangesAsync();

            var machine = new Machine
            {
                Model = "Test Machine",
                StoreId = store.Id,
                RowVersion = null!
            };

            setupContext.Machines.Add(machine);
            await setupContext.SaveChangesAsync();

            var machineId = machine.Id;

            await using var contextA = database.CreateContext();

            var machineA = await contextA.Machines.FindAsync(machineId);

            // Act
            machineA!.Model = "Updated Machine";
            await contextA.SaveChangesAsync();

            // Reload the machine with its latest RowVersion.
            await using var contextB = database.CreateContext();

            var machineB = await contextB.Machines.FindAsync(machineId);

            machineB!.Model = "Updated Again";
            await contextB.SaveChangesAsync();

            // Assert
            Assert.Equal("Updated Again", machineB.Model);
        }

        [Fact]
        public async Task SqlServer_ConcurrentUpdates_ThrowsConcurrencyException()
        {
            // Arrange: initialize the dedicated SQL Server test database.
            var database = await SqlServerTestDatabase.CreateAsync();

            await using var setupContext = database.CreateContext();

            var store = new Store
            {
                Name = "Concurrency Test Store"
            };

            setupContext.Stores.Add(store);
            await setupContext.SaveChangesAsync();

            var machine = new Machine
            {
                Model = "Concurrency Test Machine",
                StoreId = store.Id,
                RowVersion = null!
            };

            setupContext.Machines.Add(machine);
            await setupContext.SaveChangesAsync();

            var machineId = machine.Id;

            await using var contextA = database.CreateContext();
            await using var contextB = database.CreateContext();

            // Both contexts load the same machine and RowVersion.
            var machineA = await contextA.Machines.FindAsync(machineId);
            var machineB = await contextB.Machines.FindAsync(machineId);

            Assert.NotNull(machineA);
            Assert.NotNull(machineB);

            Assert.Equal(machineA.RowVersion, machineB.RowVersion);

            // Act: Context A updates successfully.
            machineA.Model = "Updated by A";
            await contextA.SaveChangesAsync();

            // Context B attempts to save its outdated version.
            machineB.Model = "Updated by B";

            // Assert: SQL Server detects the concurrency conflict.
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
                () => contextB.SaveChangesAsync());

            // Verify that Context A's changes remain in the database.
            await using var verificationContext = database.CreateContext();

            var savedMachine = await verificationContext.Machines
                .AsNoTracking()
                .FirstAsync(m => m.Id == machineId);

            Assert.Equal("Updated by A", savedMachine.Model);
        }

    }
}
