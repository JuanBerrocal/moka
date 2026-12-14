using Microsoft.Extensions.Logging.Abstractions;
using Moka.DTOs;
using Moka.Models;
using Moka.Tests.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using StoreServiceClass = Moka.Services.StoreService;


namespace moka.Tests.Services.StoreService
{
    public class UpdateStoreTests
    {
        [Fact]
        public async Task UpdateStoreAsync_ExistingStore_UpdatesSuccessfully()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "OLD STORE" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            var dto = new UpdateStoreDto
            {
                Name = "NEW STORE"
            };

            var result = await service.UpdateStoreAsync(store.Id, dto);

            Assert.True(result);

            var updatedStore = await context.Stores.FindAsync(store.Id);
            Assert.Equal("NEW STORE", updatedStore!.Name);
        }

        [Fact]
        public async Task UpdateStoreAsync_NonExistentStore_ReturnsFalse()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            var dto = new UpdateStoreDto
            {
                Name = "NEW STORE"
            };

            var result = await service.UpdateStoreAsync(999, dto);

            Assert.False(result);
        }

        [Fact]
        public async Task UpdateStoreAsync_UpdatesAllFields()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "OLD STORE" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            var dto = new UpdateStoreDto
            {
                Name = "SEVILLE WAREHOUSE",
                SapCode = "SAP001",
                TradeName = "COFFEE SOLUTIONS",
                Address = "MAIN STREET 10",
                PostalCode = "41001",
                City = "SEVILLE",
                TaxId = "B12345678",
                Notes = "Main warehouse"
            };

            var result = await service.UpdateStoreAsync(store.Id, dto);

            Assert.True(result);

            var updatedStore = await context.Stores.FindAsync(store.Id);

            Assert.NotNull(updatedStore);
            Assert.Equal("SEVILLE WAREHOUSE", updatedStore.Name);
            Assert.Equal("SAP001", updatedStore.SapCode);
            Assert.Equal("COFFEE SOLUTIONS", updatedStore.TradeName);
            Assert.Equal("MAIN STREET 10", updatedStore.Address);
            Assert.Equal("41001", updatedStore.PostalCode);
            Assert.Equal("SEVILLE", updatedStore.City);
            Assert.Equal("B12345678", updatedStore.TaxId);
            Assert.Equal("Main warehouse", updatedStore.Notes);
        }

        [Fact]
        public async Task UpdateStoreAsync_FieldsAreNormalized()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "OLD STORE" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            var dto = new UpdateStoreDto
            {
                Name = "  seville warehouse  ",
                SapCode = "  sap001  ",
                TradeName = "  coffee solutions  ",
                Address = "  main street 10  ",
                PostalCode = " 41001 ",
                City = " seville ",
                TaxId = " b12345678 ",
                Notes = "  Main warehouse  "
            };

            var result = await service.UpdateStoreAsync(store.Id, dto);

            Assert.True(result);

            var updatedStore = await context.Stores.FindAsync(store.Id);

            Assert.NotNull(updatedStore);
            Assert.Equal("SEVILLE WAREHOUSE", updatedStore.Name);
            Assert.Equal("SAP001", updatedStore.SapCode);
            Assert.Equal("COFFEE SOLUTIONS", updatedStore.TradeName);
            Assert.Equal("MAIN STREET 10", updatedStore.Address);
            Assert.Equal("41001", updatedStore.PostalCode);
            Assert.Equal("SEVILLE", updatedStore.City);
            Assert.Equal("B12345678", updatedStore.TaxId);
            Assert.Equal("Main warehouse", updatedStore.Notes);
        }

        [Fact]
        public async Task UpdateStoreAsync_ChangesArePersistedToDatabase()
        {
            await using var database = await TestDatabase.CreateAsync();

            int storeId;

            await using (var context = database.CreateContext())
            {
                var store = new Store
                {
                    Name = "OLD STORE"
                };

                context.Stores.Add(store);
                await context.SaveChangesAsync();

                storeId = store.Id;

                var service = new StoreServiceClass(
                    context,
                    NullLogger<StoreServiceClass>.Instance);

                var dto = new UpdateStoreDto
                {
                    Name = "UPDATED STORE",
                    City = "SEVILLE"
                };

                var result = await service.UpdateStoreAsync(storeId, dto);

                Assert.True(result);
            }

            await using (var verificationContext = database.CreateContext())
            {
                var updatedStore = await verificationContext.Stores.FindAsync(storeId);

                Assert.NotNull(updatedStore);
                Assert.Equal("UPDATED STORE", updatedStore.Name);
                Assert.Equal("SEVILLE", updatedStore.City);
            }
        }
    }
}
