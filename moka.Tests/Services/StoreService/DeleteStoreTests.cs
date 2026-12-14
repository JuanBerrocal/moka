using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moka.DTOs;
using Moka.Models;
using Moka.Models.Enums;
using Moka.Services;
using Moka.Tests.Infrastructure;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using StoreServiceClass = Moka.Services.StoreService;

namespace moka.Tests.Services.StoreService
{
    public class DeleteStoreTests
    {

        [Fact]
        public async Task DeleteStoreAsync_StoreWithoutDependencies_ReturnsDeleted()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "STORE TO DELETE" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            var result = await service.DeleteStoreAsync(store.Id);

            Assert.Equal(StoreDeletionResult.Deleted, result);
        }

        [Fact]
        public async Task DeleteStoreAsync_NonExistentStore_ReturnsNotFound()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            var result = await service.DeleteStoreAsync(999);

            Assert.Equal(StoreDeletionResult.NotFound, result);
        }

        [Fact]
        public async Task DeleteStoreAsync_StoreHasMachines_ReturnsHasMachines()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "STORE WITH MACHINES" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var machine = new Machine
            {
                Model = "COFFEE MACHINE",
                StoreId = store.Id
            };

            context.Machines.Add(machine);
            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            var result = await service.DeleteStoreAsync(store.Id);

            Assert.Equal(StoreDeletionResult.HasMachines, result);
        }

        [Fact]
        public async Task DeleteStoreAsync_StoreIsTransactionOrigin_ReturnsHasTransactions()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "ORIGIN STORE" };
            var destination = new Store { Name = "DESTINATION STORE" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var transaction = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 12, 1),
                MovementType = MovementType.Unknown
            };

            context.Transactions.Add(transaction);
            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            var result = await service.DeleteStoreAsync(origin.Id);

            Assert.Equal(StoreDeletionResult.HasTransactions, result);
        }

        [Fact]
        public async Task DeleteStoreAsync_StoreIsTransactionDestination_ReturnsHasTransactions()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "ORIGIN STORE" };
            var destination = new Store { Name = "DESTINATION STORE" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var transaction = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 12, 1),
                MovementType = MovementType.Unknown
            };

            context.Transactions.Add(transaction);
            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            var result = await service.DeleteStoreAsync(destination.Id);

            Assert.Equal(StoreDeletionResult.HasTransactions, result);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-100)]
        public async Task DeleteStoreAsync_InvalidId_ThrowsValidationException(int id)
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            await Assert.ThrowsAsync<ValidationException>(
                () => service.DeleteStoreAsync(id));
        }

        [Fact]
        public async Task DeleteStoreAsync_StoreIsDeletedFromDatabase()
        {
            await using var database = await TestDatabase.CreateAsync();

            int storeId;

            await using (var context = database.CreateContext())
            {
                var store = new Store { Name = "STORE TO DELETE" };
                context.Stores.Add(store);
                await context.SaveChangesAsync();

                storeId = store.Id;

                var service = new StoreServiceClass(
                    context,
                    NullLogger<StoreServiceClass>.Instance);

                var result = await service.DeleteStoreAsync(storeId);

                Assert.Equal(StoreDeletionResult.Deleted, result);
            }

            await using (var verificationContext = database.CreateContext())
            {
                var deletedStore = await verificationContext.Stores.FindAsync(storeId);

                Assert.Null(deletedStore);
            }
        }
    }
}
