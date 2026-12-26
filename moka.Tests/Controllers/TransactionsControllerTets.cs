
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moka.Data;
using Moka.DTOs;
using Moka.Models;
using Moka.Models.Enums;
using Moka.Tests.Infrastructure;

namespace Moka.Tests.Controllers
{
    public class TransactionsControllerTests
    {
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
                MovementType = GetValidMovementType(),
                DocumentNumber = "TEST-VALIDATION",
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

        [Fact]
        public async Task GetTransactions_ReturnsOk_WhenDatabaseIsEmpty()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            using var client = factory.CreateClient();

            // Act
            var response = await client.GetAsync("/api/Transactions");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task GetTransactions_ReturnsTransactions_WhenDatabaseContainsTransactions()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            int transactionId;

            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<MokaDbContext>();

                var origin = new Store { Name = "Origin Store" };
                var destination = new Store { Name = "Destination Store" };

                context.Stores.AddRange(origin, destination);
                await context.SaveChangesAsync();

                var transaction = new Transaction
                {
                    OriginId = origin.Id,
                    DestinationId = destination.Id,
                    Date = DateOnly.FromDateTime(DateTime.Today),
                    MovementType = GetValidMovementType(),
                    DocumentNumber = "TEST-001",
                    Temporary = false
                };

                context.Transactions.Add(transaction);
                await context.SaveChangesAsync();

                transactionId = transaction.Id;
            }

            using var client = factory.CreateClient();

            // Act
            var response = await client.GetAsync("/api/Transactions");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var content = await response.Content.ReadAsStringAsync();

            Assert.Contains(transactionId.ToString(), content);
        }

        [Fact]
        public async Task GetTransactionById_ReturnsTransaction_WhenTransactionExists()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            int transactionId;

            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<MokaDbContext>();

                var origin = new Store { Name = "Origin Store" };
                var destination = new Store { Name = "Destination Store" };

                context.Stores.AddRange(origin, destination);
                await context.SaveChangesAsync();

                var transaction = new Transaction
                {
                    OriginId = origin.Id,
                    DestinationId = destination.Id,
                    Date = DateOnly.FromDateTime(DateTime.Today),
                    MovementType = GetValidMovementType(),
                    DocumentNumber = "TEST-002",
                    Temporary = false
                };

                context.Transactions.Add(transaction);
                await context.SaveChangesAsync();

                transactionId = transaction.Id;
            }

            using var client = factory.CreateClient();

            // Act
            var response = await client.GetAsync(
                $"/api/Transactions/{transactionId}");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var content = await response.Content.ReadFromJsonAsync<JsonElement>();

            Assert.Equal(
                transactionId,
                content.GetProperty("id").GetInt32());
        }

        [Fact]
        public async Task GetTransactionById_ReturnsNotFound_WhenTransactionDoesNotExist()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            using var client = factory.CreateClient();

            // Act
            var response = await client.GetAsync("/api/Transactions/999");

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task CreateTransaction_ReturnsCreated_WhenDataIsValid()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            int originId;
            int destinationId;
            int machineId;

            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<MokaDbContext>();

                var origin = new Store { Name = "Origin Store" };
                var destination = new Store { Name = "Destination Store" };

                context.Stores.AddRange(origin, destination);
                await context.SaveChangesAsync();

                originId = origin.Id;
                destinationId = destination.Id;

                var machine = new Machine
                {
                    Model = "TEST MACHINE",
                    StoreId = originId,
                    Type = MachineType.Machine,
                    State = MachineState.Ready
                };

                context.Machines.Add(machine);
                await context.SaveChangesAsync();

                machineId = machine.Id;
            }

            using var client = factory.CreateClient();

            var dto = new CreateTransactionDto
            {
                OriginId = originId,
                DestinationId = destinationId,
                Date = DateOnly.FromDateTime(DateTime.Today),
                MovementType = GetValidMovementType(),
                DocumentNumber = "TEST-003",
                Temporary = false,
                TransactionLines = new List<CreateTransactionLineDto>
                {
                    new CreateTransactionLineDto
                    {
                        MachineId = machineId
                    }
                }
            };

            // Act
            var response = await client.PostAsJsonAsync(
                "/api/Transactions", dto);

            // Assert
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var result = await response.Content.ReadFromJsonAsync<JsonElement>();

            Assert.True(
                result.GetProperty("transactionId").GetInt32() > 0);

            // Verify that the machine's physical location was updated.
            await using var verificationScope =
                factory.Services.CreateAsyncScope();

            var verificationContext = verificationScope.ServiceProvider
                .GetRequiredService<MokaDbContext>();

            var updatedMachine = await verificationContext.Machines
                .SingleAsync(m => m.Id == machineId);

            Assert.Equal(destinationId, updatedMachine.StoreId);
        }

        private static MovementType GetValidMovementType()
        {
            return Enum.GetValues<MovementType>()
                .First(m => m != MovementType.Unknown);
        }

        [Fact]
        public async Task CreateTransaction_ReturnsBadRequest_WhenTransactionLinesAreEmpty()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            var dto = await CreateValidTransactionDtoAsync(factory);
            dto.TransactionLines.Clear();

            using var client = factory.CreateClient();

            // Act
            var response = await client.PostAsJsonAsync("/api/Transactions", dto);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateTransaction_ReturnsBadRequest_WhenOriginAndDestinationAreEqual()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            var dto = await CreateValidTransactionDtoAsync(factory);
            dto.DestinationId = dto.OriginId;

            using var client = factory.CreateClient();

            // Act
            var response = await client.PostAsJsonAsync("/api/Transactions", dto);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateTransaction_ReturnsBadRequest_WhenMovementTypeIsUnknown()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            var dto = await CreateValidTransactionDtoAsync(factory);
            dto.MovementType = MovementType.Unknown;

            using var client = factory.CreateClient();

            // Act
            var response = await client.PostAsJsonAsync("/api/Transactions", dto);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateTransaction_ReturnsBadRequest_WhenMachineIsDuplicated()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            var dto = await CreateValidTransactionDtoAsync(factory);

            var machineId = dto.TransactionLines[0].MachineId;

            dto.TransactionLines.Add(
                new CreateTransactionLineDto
                {
                    MachineId = machineId
                });

            using var client = factory.CreateClient();

            // Act
            var response = await client.PostAsJsonAsync("/api/Transactions", dto);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateTransaction_ReturnsBadRequest_WhenProcessExceedsMaximumLength()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            var dto = await CreateValidTransactionDtoAsync(factory);
            dto.Process = new string('A', 41);

            using var client = factory.CreateClient();

            // Act
            var response = await client.PostAsJsonAsync("/api/Transactions", dto);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task CreateTransaction_ReturnsWarning_WhenMachineStoreDiffersFromOrigin()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            var dto = await CreateValidTransactionDtoAsync(factory);
            var machineId = dto.TransactionLines[0].MachineId;

            int previousStoreId;

            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<MokaDbContext>();

                var previousStore = new Store { Name = "Previous Store" };
                context.Stores.Add(previousStore);
                await context.SaveChangesAsync();

                previousStoreId = previousStore.Id;

                var machine = await context.Machines
                    .SingleAsync(m => m.Id == machineId);

                machine.StoreId = previousStoreId;

                await context.SaveChangesAsync();
            }

            using var client = factory.CreateClient();

            // Act
            var response = await client.PostAsJsonAsync(
                "/api/Transactions", dto);

            // Assert
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var result = await response.Content.ReadFromJsonAsync<JsonElement>();

            var warnings = result.GetProperty("warnings");

            Assert.Single(warnings.EnumerateArray());

            var warning = warnings[0];

            Assert.Equal(
                machineId,
                warning.GetProperty("machineId").GetInt32());

            Assert.Equal(
                previousStoreId,
                warning.GetProperty("previousStoreId").GetInt32());

            Assert.Equal(
                dto.OriginId,
                warning.GetProperty("actualOriginId").GetInt32());

            // The transaction must still update the machine's location.
            await using var verificationScope =
                factory.Services.CreateAsyncScope();

            var verificationContext = verificationScope.ServiceProvider
                .GetRequiredService<MokaDbContext>();

            var updatedMachine = await verificationContext.Machines
                .SingleAsync(m => m.Id == machineId);

            Assert.Equal(dto.DestinationId, updatedMachine.StoreId);
        }

        [Fact]
        public async Task CreateTransaction_UpdatesMachineStore_WhenTransactionIsNotTemporary()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            var dto = await CreateValidTransactionDtoAsync(factory);
            dto.Temporary = false;

            var machineId = dto.TransactionLines[0].MachineId;

            using var client = factory.CreateClient();

            // Act
            var response = await client.PostAsJsonAsync(
                "/api/Transactions", dto);

            // Assert
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            await using var verificationScope =
                factory.Services.CreateAsyncScope();

            var verificationContext = verificationScope.ServiceProvider
                .GetRequiredService<MokaDbContext>();

            var machine = await verificationContext.Machines
                .SingleAsync(m => m.Id == machineId);

            Assert.Equal(dto.DestinationId, machine.StoreId);
        }

        [Fact]
        public async Task CreateTransaction_UpdatesMachineStore_WhenTransactionIsTemporary()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            var dto = await CreateValidTransactionDtoAsync(factory);
            dto.Temporary = true;

            var machineId = dto.TransactionLines[0].MachineId;

            using var client = factory.CreateClient();

            // Act
            var response = await client.PostAsJsonAsync(
                "/api/Transactions", dto);

            // Assert
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            await using var verificationScope =
                factory.Services.CreateAsyncScope();

            var verificationContext = verificationScope.ServiceProvider
                .GetRequiredService<MokaDbContext>();

            var machine = await verificationContext.Machines
                .SingleAsync(m => m.Id == machineId);

            Assert.Equal(dto.DestinationId, machine.StoreId);
        }

        [Fact]
        public async Task CreateTransaction_UpdatesAllMachines_WhenMultipleMachinesAreIncluded()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            var dto = await CreateValidTransactionDtoAsync(factory);

            int secondMachineId;

            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<MokaDbContext>();

                var secondMachine = new Machine
                {
                    Model = "SECOND TEST MACHINE",
                    StoreId = dto.OriginId,
                    Type = MachineType.Grinder,
                    State = MachineState.Ready
                };

                context.Machines.Add(secondMachine);
                await context.SaveChangesAsync();

                secondMachineId = secondMachine.Id;
            }

            dto.TransactionLines.Add(
                new CreateTransactionLineDto
                {
                    MachineId = secondMachineId
                });

            using var client = factory.CreateClient();

            // Act
            var response = await client.PostAsJsonAsync(
                "/api/Transactions", dto);

            // Assert
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            await using var verificationScope =
                factory.Services.CreateAsyncScope();

            var verificationContext = verificationScope.ServiceProvider
                .GetRequiredService<MokaDbContext>();

            var machines = await verificationContext.Machines
                .Where(m => m.Id == dto.TransactionLines[0].MachineId ||
                            m.Id == secondMachineId)
                .ToListAsync();

            Assert.Equal(2, machines.Count);

            Assert.All(
                machines,
                machine => Assert.Equal(dto.DestinationId, machine.StoreId));
        }

        [Fact]
        public async Task GetMachineTransactions_ReturnsCreatedTransaction_WhenTransactionExists()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            var dto = await CreateValidTransactionDtoAsync(factory);
            dto.DocumentNumber = "HISTORY-TEST-001";

            var machineId = dto.TransactionLines[0].MachineId;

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

            // Act
            var response = await client.GetAsync(
                $"/api/Machines/{machineId}/transactions");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var content = await response.Content.ReadAsStringAsync();

            Assert.Contains(transactionId.ToString(), content);
            Assert.Contains("HISTORY-TEST-001", content);
        }

    }
}
