using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Moka.Models;
using Moka.Tests.Infrastructure;
using StoreServiceClass = Moka.Services.StoreService;

namespace moka.Tests.Services.StoreService
{
    public class GetStoreByIdTests
    {
        [Fact]
        public async Task GetStoreByIdAsync_ExistingId_ReturnsStore()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store
            {
                Name = "SEVILLE WAREHOUSE",
                SapCode = "SAP001",
                City = "SEVILLE"
            };

            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoreByIdAsync(store.Id);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(store.Id, result.Id);
            Assert.Equal("SEVILLE WAREHOUSE", result.Name);
            Assert.Equal("SAP001", result.SapCode);
        }

        [Fact]
        public async Task GetStoreByIdAsync_NonExistentId_ReturnsNull()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoreByIdAsync(999);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task GetStoreByIdAsync_ReturnsCorrectStoreDto()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store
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

            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoreByIdAsync(store.Id);

            // Assert
            Assert.NotNull(result);

            Assert.Equal(store.Id, result.Id);
            Assert.Equal("SEVILLE WAREHOUSE", result.Name);
            Assert.Equal("SAP001", result.SapCode);
            Assert.Equal("COFFEE SOLUTIONS", result.TradeName);
            Assert.Equal("MAIN STREET 10", result.Address);
            Assert.Equal("41001", result.PostalCode);
            Assert.Equal("SEVILLE", result.City);
            Assert.Equal("B12345678", result.TaxId);
            Assert.Equal("Main warehouse", result.Notes);
        }

    }
}
