
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moka.DTOs;
using Moka.Models;
using Moka.Models.Enums;
using Moka.Services;
using Moka.Tests.Infrastructure;
using Xunit;

namespace Moka.Tests.Services
{
    public class TransactionServiceTests
    {
        [Fact]
        public async Task CreateTransactionAsync_ValidTransaction_UpdatesMachineStore()
        {
            // ARRANGE: Create a temporary database.
            await using var database = await TestDatabase.CreateAsync();

            await using var context = database.CreateContext();

            // Create the origin and destination stores.
            var origin = new Store
            {
                Name = "Origin Store"
            };

            var destination = new Store
            {
                Name = "Destination Store"
            };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            // Create a machine initially located in the origin store.
            var machine = new Machine
            {
                Model = "Test Coffee Machine",
                StoreId = origin.Id
            };

            context.Machines.Add(machine);
            await context.SaveChangesAsync();

            // Instantiate the service.
            var logger = NullLogger<TransactionService>.Instance;

            var service = new TransactionService(context, logger);

            // ACT: Create a transaction.
            var movementType = Enum.GetValues<MovementType>()
                .First(value => value != MovementType.Unknown);

            var dto = new CreateTransactionDto
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = movementType,
                Temporary = false,
                TransactionLines = new List<CreateTransactionLineDto>
                {
                    new CreateTransactionLineDto
                    {
                        MachineId = machine.Id
                    }
                }
            };

            var result = await service.CreateTransactionAsync(dto);

            // ASSERT: Verify the transaction was created.
            Assert.True(result.TransactionId > 0);
            Assert.Empty(result.Warnings);

            // Verify that the machine now belongs to the destination store.
            await using var verificationContext = database.CreateContext();

            var updatedMachine = await verificationContext.Machines
                .AsNoTracking()
                .FirstAsync(m => m.Id == machine.Id);




            Assert.Equal(destination.Id, updatedMachine.StoreId);

            // Verify that the transaction was saved.
            var savedTransaction = await verificationContext.Transactions
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == result.TransactionId);

            Assert.NotNull(savedTransaction);
            Assert.Equal(origin.Id, savedTransaction.OriginId);
            Assert.Equal(destination.Id, savedTransaction.DestinationId);
        }


        [Fact]
        public async Task CreateTransactionAsync_MachineStoreDiffersFromOrigin_CreatesTransactionWithWarning()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var recordedStore = new Store { Name = "Recorded Store" };
            var origin = new Store { Name = "Declared Origin" };
            var destination = new Store { Name = "Destination" };

            context.Stores.AddRange(recordedStore, origin, destination);
            await context.SaveChangesAsync();

            var machine = new Machine
            {
                Model = "Test Coffee Machine",
                StoreId = recordedStore.Id
            };

            context.Machines.Add(machine);
            await context.SaveChangesAsync();

            var service = new TransactionService(
                context,
                NullLogger<TransactionService>.Instance);

            var movementType = Enum.GetValues<MovementType>()
                .First(value => value != MovementType.Unknown);

            var dto = new CreateTransactionDto
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = movementType,
                Temporary = false,
                TransactionLines = new List<CreateTransactionLineDto>
        {
            new CreateTransactionLineDto
            {
                MachineId = machine.Id
            }
        }
            };

            // ACT
            var result = await service.CreateTransactionAsync(dto);

            // ASSERT
            Assert.True(result.TransactionId > 0);
            Assert.Single(result.Warnings);

            Assert.Contains(
                machine.Id.ToString(),
                result.Warnings[0].Message);

            Assert.Contains(
                recordedStore.Id.ToString(),
                result.Warnings[0].Message);

            Assert.Contains(
                origin.Id.ToString(),
                result.Warnings[0].Message);

            await using var verificationContext = database.CreateContext();

            var updatedMachine = await verificationContext.Machines
                .AsNoTracking()
                .FirstAsync(m => m.Id == machine.Id);

            Assert.Equal(destination.Id, updatedMachine.StoreId);
        }

    }
}
