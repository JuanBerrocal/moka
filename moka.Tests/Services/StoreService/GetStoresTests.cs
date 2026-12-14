using Microsoft.Extensions.Logging.Abstractions;
using Moka.Models;
using Moka.Tests.Infrastructure;
using StoreServiceClass = Moka.Services.StoreService;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;

namespace moka.Tests.Services.StoreService
{
    public class GetStoresTests
    {
        [Fact]
        public async Task GetStoresAsync_ReturnsAllStores()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var stores = new List<Store>
    {
        new Store
        {
            Name = "Store A",
            SapCode = "SAP001",
            City = "Seville"
        },
        new Store
        {
            Name = "Store B",
            SapCode = "SAP002",
            City = "Madrid"
        },
        new Store
        {
            Name = "Store C",
            SapCode = "SAP003",
            City = "Barcelona"
        }
    };

            context.Stores.AddRange(stores);
            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoresAsync(
                name: null,
                sapCode: null,
                tradeName: null,
                sort: null,
                direction: null,
                page: 1,
                pageSize: 20);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(3, result.TotalItems);
            Assert.Equal(1, result.Page);
            Assert.Equal(20, result.PageSize);
            Assert.Equal(3, result.Items.Count);

            Assert.Contains(result.Items, s => s.Name == "Store A");
            Assert.Contains(result.Items, s => s.Name == "Store B");
            Assert.Contains(result.Items, s => s.Name == "Store C");
        }

        [Fact]
        public async Task GetStoresAsync_EmptyDatabase_ReturnsEmptyList()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoresAsync(
                name: null,
                sapCode: null,
                tradeName: null,
                sort: null,
                direction: null,
                page: 1,
                pageSize: 20);

            // Assert
            Assert.NotNull(result);
            Assert.Empty(result.Items);
            Assert.Equal(0, result.TotalItems);
            Assert.Equal(1, result.Page);
            Assert.Equal(20, result.PageSize);
        }

        [Fact]
        public async Task GetStoresAsync_FilterByName_ReturnsMatchingStores()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            context.Stores.AddRange(
                new Store { Name = "Seville Warehouse", SapCode = "SAP001" },
                new Store { Name = "Madrid Warehouse", SapCode = "SAP002" },
                new Store { Name = "Seville Office", SapCode = "SAP003" }
            );

            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoresAsync(
                name: "Seville",
                sapCode: null,
                tradeName: null,
                sort: null,
                direction: null,
                page: 1,
                pageSize: 20);

            // Assert
            Assert.Equal(2, result.TotalItems);
            Assert.Equal(2, result.Items.Count);

            Assert.All(result.Items, store =>
                Assert.Contains("Seville", store.Name));
        }

        [Fact]
        public async Task GetStoresAsync_FilterBySapCode_ReturnsMatchingStores()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            context.Stores.AddRange(
                new Store { Name = "Store A", SapCode = "SAP001" },
                new Store { Name = "Store B", SapCode = "SAP002" },
                new Store { Name = "Store C", SapCode = "ABC001" }
            );

            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoresAsync(
                name: null,
                sapCode: "SAP",
                tradeName: null,
                sort: null,
                direction: null,
                page: 1,
                pageSize: 20);

            // Assert
            Assert.Equal(2, result.TotalItems);
            Assert.Equal(2, result.Items.Count);

            Assert.All(result.Items, store =>
                Assert.StartsWith("SAP", store.SapCode));
        }

        [Fact]
        public async Task GetStoresAsync_FilterByTradeName_ReturnsMatchingStores()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            context.Stores.AddRange(
                new Store
                {
                    Name = "Store A",
                    SapCode = "SAP001",
                    TradeName = "Coffee Solutions"
                },
                new Store
                {
                    Name = "Store B",
                    SapCode = "SAP002",
                    TradeName = "Restaurant Equipment"
                },
                new Store
                {
                    Name = "Store C",
                    SapCode = "SAP003",
                    TradeName = "Coffee Machines"
                }
            );

            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoresAsync(
                name: null,
                sapCode: null,
                tradeName: "Coffee",
                sort: null,
                direction: null,
                page: 1,
                pageSize: 20);

            // Assert
            Assert.Equal(2, result.TotalItems);
            Assert.Equal(2, result.Items.Count);

            Assert.All(result.Items, store =>
                Assert.Contains("Coffee", store.TradeName));
        }

        [Fact]
        public async Task GetStoresAsync_NameFilter_IsCaseInsensitive()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            context.Stores.AddRange(
                new Store { Name = "Seville Warehouse", SapCode = "SAP001" },
                new Store { Name = "Madrid Warehouse", SapCode = "SAP002" },
                new Store { Name = "SEVILLE OFFICE", SapCode = "SAP003" }
            );

            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoresAsync(
                name: "sEvIlLe",
                sapCode: null,
                tradeName: null,
                sort: null,
                direction: null,
                page: 1,
                pageSize: 20);

            // Assert
            Assert.Equal(2, result.TotalItems);
            Assert.Equal(2, result.Items.Count);
        }

        [Fact]
        public async Task GetStoresAsync_SapCodeFilter_IsCaseInsensitive()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            context.Stores.AddRange(
                new Store { Name = "Store A", SapCode = "SAP001" },
                new Store { Name = "Store B", SapCode = "sap002" },
                new Store { Name = "Store C", SapCode = "ABC001" }
            );

            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoresAsync(
                name: null,
                sapCode: "sAp",
                tradeName: null,
                sort: null,
                direction: null,
                page: 1,
                pageSize: 20);

            // Assert
            Assert.Equal(2, result.TotalItems);
            Assert.Equal(2, result.Items.Count);
        }

        [Fact]
        public async Task GetStoresAsync_TradeNameFilter_IsCaseInsensitive()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            context.Stores.AddRange(
                new Store
                {
                    Name = "Store A",
                    SapCode = "SAP001",
                    TradeName = "Coffee Solutions"
                },
                new Store
                {
                    Name = "Store B",
                    SapCode = "SAP002",
                    TradeName = "COFFEE MACHINES"
                },
                new Store
                {
                    Name = "Store C",
                    SapCode = "SAP003",
                    TradeName = "Restaurant Equipment"
                }
            );

            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoresAsync(
                name: null,
                sapCode: null,
                tradeName: "cOfFeE",
                sort: null,
                direction: null,
                page: 1,
                pageSize: 20);

            // Assert
            Assert.Equal(2, result.TotalItems);
            Assert.Equal(2, result.Items.Count);
        }

        [Fact]
        public async Task GetStoresAsync_SortByNameAscending_ReturnsStoresInOrder()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            context.Stores.AddRange(
                new Store { Name = "Seville Warehouse", SapCode = "SAP001" },
                new Store { Name = "Barcelona Warehouse", SapCode = "SAP002" },
                new Store { Name = "Madrid Warehouse", SapCode = "SAP003" }
            );

            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoresAsync(
                name: null,
                sapCode: null,
                tradeName: null,
                sort: "name",
                direction: "asc",
                page: 1,
                pageSize: 20);

            // Assert
            Assert.Equal(3, result.TotalItems);

            Assert.Equal("Barcelona Warehouse", result.Items[0].Name);
            Assert.Equal("Madrid Warehouse", result.Items[1].Name);
            Assert.Equal("Seville Warehouse", result.Items[2].Name);
        }

        [Fact]
        public async Task GetStoresAsync_SortBySapCodeAscending_ReturnsStoresInOrder()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            context.Stores.AddRange(
                new Store { Name = "Store A", SapCode = "SAP003" },
                new Store { Name = "Store B", SapCode = "SAP001" },
                new Store { Name = "Store C", SapCode = "SAP002" }
            );

            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoresAsync(
                name: null,
                sapCode: null,
                tradeName: null,
                sort: "sapCode",
                direction: "asc",
                page: 1,
                pageSize: 20);

            // Assert
            Assert.Equal(3, result.TotalItems);

            Assert.Equal("SAP001", result.Items[0].SapCode);
            Assert.Equal("SAP002", result.Items[1].SapCode);
            Assert.Equal("SAP003", result.Items[2].SapCode);
        }

        [Fact]
        public async Task GetStoresAsync_SortByIdAscending_ReturnsStoresInOrder()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            context.Stores.AddRange(
                new Store { Name = "Store A", SapCode = "SAP001" },
                new Store { Name = "Store B", SapCode = "SAP002" },
                new Store { Name = "Store C", SapCode = "SAP003" }
            );

            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoresAsync(
                name: null,
                sapCode: null,
                tradeName: null,
                sort: "id",
                direction: "asc",
                page: 1,
                pageSize: 20);

            // Assert
            Assert.Equal(3, result.TotalItems);

            Assert.True(result.Items[0].Id < result.Items[1].Id);
            Assert.True(result.Items[1].Id < result.Items[2].Id);
        }

        [Fact]
        public async Task GetStoresAsync_SortByTradeNameAscending_ReturnsStoresInOrder()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            context.Stores.AddRange(
                new Store { Name = "Store A", TradeName = "Coffee Solutions" },
                new Store { Name = "Store B", TradeName = "Restaurant Equipment" },
                new Store { Name = "Store C", TradeName = "Bar Equipment" }
            );

            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoresAsync(
                name: null,
                sapCode: null,
                tradeName: null,
                sort: "tradeName",
                direction: "asc",
                page: 1,
                pageSize: 20);

            // Assert
            Assert.Equal(3, result.TotalItems);

            Assert.Equal("Bar Equipment", result.Items[0].TradeName);
            Assert.Equal("Coffee Solutions", result.Items[1].TradeName);
            Assert.Equal("Restaurant Equipment", result.Items[2].TradeName);
        }

        [Fact]
        public async Task GetStoresAsync_SortDescending_ReturnsStoresInOrder()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            context.Stores.AddRange(
                new Store { Name = "Barcelona Warehouse" },
                new Store { Name = "Madrid Warehouse" },
                new Store { Name = "Seville Warehouse" }
            );

            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoresAsync(
                name: null,
                sapCode: null,
                tradeName: null,
                sort: "name",
                direction: "desc",
                page: 1,
                pageSize: 20);

            // Assert
            Assert.Equal(3, result.TotalItems);

            Assert.Equal("Seville Warehouse", result.Items[0].Name);
            Assert.Equal("Madrid Warehouse", result.Items[1].Name);
            Assert.Equal("Barcelona Warehouse", result.Items[2].Name);
        }

        [Fact]
        public async Task GetStoresAsync_Pagination_ReturnsRequestedPage()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            context.Stores.AddRange(
                new Store { Name = "Store A" },
                new Store { Name = "Store B" },
                new Store { Name = "Store C" },
                new Store { Name = "Store D" },
                new Store { Name = "Store E" }
            );

            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoresAsync(
                name: null,
                sapCode: null,
                tradeName: null,
                sort: "name",
                direction: "asc",
                page: 2,
                pageSize: 2);

            // Assert
            Assert.Equal(5, result.TotalItems);
            Assert.Equal(2, result.Page);
            Assert.Equal(2, result.PageSize);
            Assert.Equal(2, result.Items.Count);

            Assert.Equal("Store C", result.Items[0].Name);
            Assert.Equal("Store D", result.Items[1].Name);
        }

        [Fact]
        public async Task GetStoresAsync_LastPage_ReturnsRemainingStores()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            context.Stores.AddRange(
                new Store { Name = "Store A" },
                new Store { Name = "Store B" },
                new Store { Name = "Store C" },
                new Store { Name = "Store D" },
                new Store { Name = "Store E" }
            );

            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoresAsync(
                name: null,
                sapCode: null,
                tradeName: null,
                sort: "name",
                direction: "asc",
                page: 3,
                pageSize: 2);

            // Assert
            Assert.Equal(5, result.TotalItems);
            Assert.Equal(3, result.Page);
            Assert.Equal(2, result.PageSize);
            Assert.Single(result.Items);

            Assert.Equal("Store E", result.Items[0].Name);
        }

        [Fact]
        public async Task GetStoresAsync_PageBeyondAvailableResults_ReturnsEmptyList()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            context.Stores.AddRange(
                new Store { Name = "Store A" },
                new Store { Name = "Store B" },
                new Store { Name = "Store C" }
            );

            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoresAsync(
                name: null,
                sapCode: null,
                tradeName: null,
                sort: "name",
                direction: "asc",
                page: 5,
                pageSize: 2);

            // Assert
            Assert.Equal(3, result.TotalItems);
            Assert.Equal(5, result.Page);
            Assert.Equal(2, result.PageSize);
            Assert.Empty(result.Items);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetStoresAsync_InvalidPage_ThrowsValidationException(int page)
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act & Assert
            await Assert.ThrowsAsync<ValidationException>(() =>
                service.GetStoresAsync(
                    name: null,
                    sapCode: null,
                    tradeName: null,
                    sort: null,
                    direction: null,
                    page: page,
                    pageSize: 20));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(101)]
        public async Task GetStoresAsync_InvalidPageSize_ThrowsValidationException(int pageSize)
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act & Assert
            await Assert.ThrowsAsync<ValidationException>(() =>
                service.GetStoresAsync(
                    name: null,
                    sapCode: null,
                    tradeName: null,
                    sort: null,
                    direction: null,
                    page: 1,
                    pageSize: pageSize));
        }

        [Fact]
        public async Task GetStoresAsync_DefaultSorting_ReturnsStoresByNameAscending()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            context.Stores.AddRange(
                new Store { Name = "Seville Warehouse" },
                new Store { Name = "Barcelona Warehouse" },
                new Store { Name = "Madrid Warehouse" }
            );

            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoresAsync(
                name: null,
                sapCode: null,
                tradeName: null,
                sort: null,
                direction: null,
                page: 1,
                pageSize: 20);

            // Assert
            Assert.Equal(3, result.TotalItems);

            Assert.Equal("Barcelona Warehouse", result.Items[0].Name);
            Assert.Equal("Madrid Warehouse", result.Items[1].Name);
            Assert.Equal("Seville Warehouse", result.Items[2].Name);
        }

        [Fact]
        public async Task GetStoresAsync_UnknownSortField_ReturnsStoresByNameAscending()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            context.Stores.AddRange(
                new Store { Name = "Seville Warehouse" },
                new Store { Name = "Barcelona Warehouse" },
                new Store { Name = "Madrid Warehouse" }
            );

            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            // Act
            var result = await service.GetStoresAsync(
                name: null,
                sapCode: null,
                tradeName: null,
                sort: "unknownField",
                direction: "asc",
                page: 1,
                pageSize: 20);

            // Assert
            Assert.Equal(3, result.TotalItems);

            Assert.Equal("Barcelona Warehouse", result.Items[0].Name);
            Assert.Equal("Madrid Warehouse", result.Items[1].Name);
            Assert.Equal("Seville Warehouse", result.Items[2].Name);
        }
    }
}
