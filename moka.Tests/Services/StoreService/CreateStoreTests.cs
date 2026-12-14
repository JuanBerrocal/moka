using Microsoft.EntityFrameworkCore;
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
    public class CreateStoreTests
    {

        [Fact]
        public async Task CreateStoreAsync_ValidStore_CreatesStore()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            var dto = new CreateStoreDto
            {
                Name = "Seville Warehouse",
                SapCode = "SAP001",
                City = "Seville"
            };

            // Act
            var result = await service.CreateStoreAsync(dto);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Id > 0);
            Assert.Equal("SEVILLE WAREHOUSE", result.Name);

            Assert.Equal(1, await context.Stores.CountAsync());
        }

        [Fact]
        public async Task CreateStoreAsync_ValidStore_ReturnsCorrectStoreDto()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            var dto = new CreateStoreDto
            {
                Name = "Seville Warehouse",
                SapCode = "SAP001",
                TradeName = "Coffee Solutions",
                Address = "Main Street 10",
                PostalCode = "41001",
                City = "Seville",
                TaxId = "B12345678",
                Notes = "Main warehouse"
            };

            // Act
            var result = await service.CreateStoreAsync(dto);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Id > 0);

            Assert.Equal("SEVILLE WAREHOUSE", result.Name);
            Assert.Equal("SAP001", result.SapCode);
            Assert.Equal("COFFEE SOLUTIONS", result.TradeName);
            Assert.Equal("MAIN STREET 10", result.Address);
            Assert.Equal("41001", result.PostalCode);
            Assert.Equal("SEVILLE", result.City);
            Assert.Equal("B12345678", result.TaxId);
            Assert.Equal("Main warehouse", result.Notes);
        }

        [Fact]
        public async Task CreateStoreAsync_StoreFields_AreNormalized()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            var dto = new CreateStoreDto
            {
                Name = "  Seville Warehouse  ",
                SapCode = "  sap001  ",
                TradeName = "  Coffee Solutions  ",
                Address = "  Main Street 10  ",
                PostalCode = "  41001  ",
                City = "  Seville  ",
                TaxId = "  b12345678  ",
                Notes = "  Main warehouse notes  "
            };

            // Act
            var result = await service.CreateStoreAsync(dto);

            // Assert
            Assert.Equal("SEVILLE WAREHOUSE", result.Name);
            Assert.Equal("SAP001", result.SapCode);
            Assert.Equal("COFFEE SOLUTIONS", result.TradeName);
            Assert.Equal("MAIN STREET 10", result.Address);
            Assert.Equal("41001", result.PostalCode);
            Assert.Equal("SEVILLE", result.City);
            Assert.Equal("B12345678", result.TaxId);
            Assert.Equal("Main warehouse notes", result.Notes);
        }

        [Fact]
        public async Task CreateStoreAsync_OptionalFieldsNull_CreatesStore()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            var dto = new CreateStoreDto
            {
                Name = "Seville Warehouse"
            };

            // Act
            var result = await service.CreateStoreAsync(dto);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Id > 0);
            Assert.Equal("SEVILLE WAREHOUSE", result.Name);

            Assert.Null(result.SapCode);
            Assert.Null(result.TradeName);
            Assert.Null(result.Address);
            Assert.Null(result.PostalCode);
            Assert.Null(result.City);
            Assert.Null(result.TaxId);
            Assert.Null(result.Notes);
        }

        [Fact]
        public async Task CreateStoreAsync_StoreIsSavedToDatabase()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();

            var dto = new CreateStoreDto
            {
                Name = "Madrid Warehouse",
                SapCode = "SAP002",
                City = "Madrid"
            };

            int storeId;

            await using (var context = database.CreateContext())
            {
                var service = new StoreServiceClass(
                    context,
                    NullLogger<StoreServiceClass>.Instance);

                // Act
                var result = await service.CreateStoreAsync(dto);

                storeId = result.Id;
            }

            // Assert
            await using var verificationContext = database.CreateContext();

            var savedStore = await verificationContext.Stores
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == storeId);

            Assert.NotNull(savedStore);
            Assert.Equal("MADRID WAREHOUSE", savedStore.Name);
            Assert.Equal("SAP002", savedStore.SapCode);
            Assert.Equal("MADRID", savedStore.City);
        }
    }
}
