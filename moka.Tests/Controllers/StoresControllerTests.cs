
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moka.Data;
using Moka.DTOs;
using Moka.Models;
using Moka.Models.Enums;
using Moka.Tests.Infrastructure;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Moka.Tests.Controllers
{
    public class StoresControllerTests
    {
        [Fact]
        public async Task GetStores_ReturnsOk_WhenDatabaseIsEmpty()
        {
            using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            using var client = factory.CreateClient();

            var response = await client.GetAsync("/api/Store");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var result = await response.Content
                .ReadFromJsonAsync<PagedResult<StoreDto>>();

            Assert.NotNull(result);
            Assert.Equal(0, result.TotalItems);
            Assert.Empty(result.Items);
        }

        [Fact]
        public async Task GetStores_ReturnsFilteredStores_WhenNameIsProvided()
        {
            using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            await CreateStoreAsync(factory, "ALPHA STORE");
            await CreateStoreAsync(factory, "BETA STORE");

            using var client = factory.CreateClient();

            var response = await client.GetAsync(
                "/api/Store?name=ALPHA");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var result = await response.Content
                .ReadFromJsonAsync<PagedResult<StoreDto>>();

            Assert.NotNull(result);
            Assert.Equal(1, result.TotalItems);
            Assert.Single(result.Items);
            Assert.Equal("ALPHA STORE", result.Items[0].Name);
        }

        [Fact]
        public async Task GetStoreById_ReturnsStore_WhenStoreExists()
        {
            using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            var storeId = await CreateStoreAsync(
                factory, "TEST STORE");

            using var client = factory.CreateClient();

            var response = await client.GetAsync(
                $"/api/Store/{storeId}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var result = await response.Content
                .ReadFromJsonAsync<StoreDto>();

            Assert.NotNull(result);
            Assert.Equal(storeId, result.Id);
            Assert.Equal("TEST STORE", result.Name);
        }

        [Fact]
        public async Task GetStoreById_ReturnsNotFound_WhenStoreDoesNotExist()
        {
            using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            using var client = factory.CreateClient();

            var response = await client.GetAsync("/api/Store/999");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            var result = await response.Content
                .ReadFromJsonAsync<NotFoundResponse>();

            Assert.NotNull(result);
            Assert.Equal("Store 999 not found.", result.Message);
        }

        [Fact]
        public async Task CreateStore_ReturnsCreated_WhenDataIsValid()
        {
            using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            using var client = factory.CreateClient();

            var dto = new CreateStoreDto
            {
                Name = "Test Store",
                SapCode = "12345",
                TradeName = "Test Trade",
                Address = "Test Address",
                PostalCode = "41001",
                City = "Seville",
                TaxId = "B12345678",
                Notes = "Integration test"
            };

            var response = await client.PostAsJsonAsync(
                "/api/Store", dto);

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var result = await response.Content
                .ReadFromJsonAsync<StoreDto>();

            Assert.NotNull(result);
            Assert.True(result.Id > 0);
            Assert.Equal("TEST STORE", result.Name);

            // Verify that the store was actually persisted.
            await using var scope = factory.Services.CreateAsyncScope();

            var context = scope.ServiceProvider
                .GetRequiredService<MokaDbContext>();

            var savedStore = await context.Stores
                .FirstOrDefaultAsync(s => s.Id == result.Id);

            Assert.NotNull(savedStore);
            Assert.Equal("TEST STORE", savedStore.Name);
        }
        [Fact]
        public async Task UpdateStore_ReturnsNoContent_WhenStoreExists()
        {
            using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            var storeId = await CreateStoreAsync(factory, "OLD STORE");

            using var client = factory.CreateClient();

            var dto = new UpdateStoreDto
            {
                Name = "Updated Store",
                SapCode = "54321",
                City = "Seville"
            };

            var response = await client.PutAsJsonAsync(
                $"/api/Store/{storeId}", dto);

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            await using var scope = factory.Services.CreateAsyncScope();

            var context = scope.ServiceProvider
                .GetRequiredService<MokaDbContext>();

            var updatedStore = await context.Stores
                .FirstOrDefaultAsync(s => s.Id == storeId);

            Assert.NotNull(updatedStore);
            Assert.Equal("UPDATED STORE", updatedStore.Name);
            Assert.Equal("54321", updatedStore.SapCode);
            Assert.Equal("SEVILLE", updatedStore.City);
        }

        [Fact]
        public async Task UpdateStore_ReturnsNotFound_WhenStoreDoesNotExist()
        {
            using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            using var client = factory.CreateClient();

            var dto = new UpdateStoreDto
            {
                Name = "Updated Store"
            };

            var response = await client.PutAsJsonAsync(
                "/api/Store/999", dto);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task DeleteStore_ReturnsNoContent_WhenStoreCanBeDeleted()
        {
            using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            var storeId = await CreateStoreAsync(factory, "STORE TO DELETE");

            using var client = factory.CreateClient();

            var response = await client.DeleteAsync(
                $"/api/Store/{storeId}");

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            await using var scope = factory.Services.CreateAsyncScope();

            var context = scope.ServiceProvider
                .GetRequiredService<MokaDbContext>();

            var deletedStore = await context.Stores
                .FirstOrDefaultAsync(s => s.Id == storeId);

            Assert.Null(deletedStore);
        }

        [Fact]
        public async Task DeleteStore_ReturnsNotFound_WhenStoreDoesNotExist()
        {
            using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            using var client = factory.CreateClient();

            var response = await client.DeleteAsync("/api/Store/999");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task DeleteStore_ReturnsConflict_WhenStoreHasMachines()
        {
            using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            var storeId = await CreateStoreAsync(factory, "STORE WITH MACHINES");

            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<MokaDbContext>();

                context.Machines.Add(new Machine
                {
                    Model = "TEST MACHINE",
                    StoreId = storeId,
                    Type = MachineType.Machine,
                    State = MachineState.Ready
                });

                await context.SaveChangesAsync();
            }

            using var client = factory.CreateClient();

            var response = await client.DeleteAsync(
                $"/api/Store/{storeId}");

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

            var message = await response.Content.ReadAsStringAsync();

            Assert.Contains(
                "Cannot delete this store because machines are currently assigned to it.",
                message);

            // Verify that the store still exists.
            await using var verificationScope =
                factory.Services.CreateAsyncScope();

            var verificationContext = verificationScope.ServiceProvider
                .GetRequiredService<MokaDbContext>();

            Assert.True(await verificationContext.Stores
                .AnyAsync(s => s.Id == storeId));
        }
        [Fact]
        public async Task DeleteStore_ReturnsConflict_WhenStoreHasTransactions()
        {
            using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            var dto = await CreateValidTransactionDtoAsync(factory);

            using var client = factory.CreateClient();

            var createResponse = await client.PostAsJsonAsync(
                "/api/Transactions", dto);

            var responseBody = await createResponse.Content.ReadAsStringAsync();
            Assert.True(
                createResponse.StatusCode == HttpStatusCode.Created,
                $"Transaction creation failed. Status: {createResponse.StatusCode}. " +
                $"Response: {responseBody}");
            
            var response = await client.DeleteAsync(
                $"/api/Store/{dto.OriginId}");

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

            var message = await response.Content.ReadAsStringAsync();

            Assert.Contains(
                "Cannot delete this store because it is referenced by historical transactions.",
                message);
        }
        [Fact]
        public async Task GetStoreMachines_ReturnsMachines_WhenStoreHasMachines()
        {
            using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            var storeId = await CreateStoreAsync(factory, "STORE WITH MACHINES");

            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<MokaDbContext>();

                context.Machines.Add(new Machine
                {
                    Model = "TEST MACHINE",
                    StoreId = storeId,
                    Type = MachineType.Machine,
                    State = MachineState.Ready
                });

                await context.SaveChangesAsync();
            }

            using var client = factory.CreateClient();

            var response = await client.GetAsync(
                $"/api/Store/{storeId}/machines");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var machines = await response.Content
                .ReadFromJsonAsync<List<MachineDto>>();

            Assert.NotNull(machines);
            Assert.Single(machines);
            Assert.Equal("TEST MACHINE", machines[0].Model);
            Assert.Equal(storeId, machines[0].StoreId);
        }
        [Fact]
        public async Task GetStoreMachines_ReturnsEmptyList_WhenStoreHasNoMachines()
        {
            using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            var storeId = await CreateStoreAsync(factory, "EMPTY STORE");

            using var client = factory.CreateClient();

            var response = await client.GetAsync(
                $"/api/Store/{storeId}/machines");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var machines = await response.Content
                .ReadFromJsonAsync<List<MachineDto>>();

            Assert.NotNull(machines);
            Assert.Empty(machines);
        }
        [Fact]
        public async Task GetStoreTransactions_ReturnsTransactions_WhenStoreHasTransactions()
        {
            using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            var dto = await CreateValidTransactionDtoAsync(factory);

            // Keep the document number within its maximum length.
            dto.DocumentNumber = "STORE-TEST-001";

            using var client = factory.CreateClient();

            var createResponse = await client.PostAsJsonAsync(
                "/api/Transactions", dto);

            var responseBody = await createResponse.Content.ReadAsStringAsync();

            Assert.True(
                createResponse.StatusCode == HttpStatusCode.Created,
                $"Transaction creation failed. Status: {createResponse.StatusCode}. " +
                $"Response: {responseBody}");

            var createdResult = JsonSerializer.Deserialize<JsonElement>(responseBody);

            var transactionId = createdResult
                .GetProperty("transactionId")
                .GetInt32();

            var response = await client.GetAsync(
                $"/api/Store/{dto.OriginId}/transactions");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var transactions = await response.Content
                .ReadFromJsonAsync<List<TransactionDto>>();

            Assert.NotNull(transactions);
            Assert.Contains(transactions, t => t.Id == transactionId);
        }
        [Fact]
        public async Task GetStoreTransactions_ReturnsEmptyList_WhenStoreHasNoTransactions()
        {
            using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            var storeId = await CreateStoreAsync(
                factory,
                "STORE WITHOUT TRANSACTIONS");

            using var client = factory.CreateClient();

            var response = await client.GetAsync(
                $"/api/Store/{storeId}/transactions");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var transactions = await response.Content
                .ReadFromJsonAsync<List<TransactionDto>>();

            Assert.NotNull(transactions);
            Assert.Empty(transactions);
        }
        private static async Task<int> CreateStoreAsync(
            CustomWebApplicationFactory factory,
            string name)
        {
            await using var scope = factory.Services.CreateAsyncScope();

            var context = scope.ServiceProvider
                .GetRequiredService<MokaDbContext>();

            var store = new Store
            {
                Name = name
            };

            context.Stores.Add(store);
            await context.SaveChangesAsync();

            return store.Id;
        }
        private class NotFoundResponse
        {
            public string Message { get; set; } = string.Empty;
        }
        private static async Task<CreateTransactionDto> CreateValidTransactionDtoAsync(
            CustomWebApplicationFactory factory)
        {
            await using var scope = factory.Services.CreateAsyncScope();

            var context = scope.ServiceProvider
                .GetRequiredService<MokaDbContext>();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machine = new Machine
            {
                Model = "TEST MACHINE",
                StoreId = origin.Id,
                Type = MachineType.Machine,
                State = MachineState.Ready
            };

            context.Machines.Add(machine);
            await context.SaveChangesAsync();

            return new CreateTransactionDto
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = DateOnly.FromDateTime(DateTime.Today),
                MovementType = Enum.GetValues<MovementType>()
                    .First(m => m != MovementType.Unknown),
                DocumentNumber = "DOC-NUMBER-TEST",
                Temporary = false,
                TransactionLines = new List<CreateTransactionLineDto>
        {
            new CreateTransactionLineDto
            {
                MachineId = machine.Id
            }
        }
            };
        }
    }
}
