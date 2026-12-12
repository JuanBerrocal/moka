using Microsoft.Extensions.Logging.Abstractions;
using Moka.Exceptions;
using Moka.Models;
using Moka.Models.Enums;
using Moka.Tests.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TransactionServiceClass = Moka.Services.TransactionService;

namespace moka.Tests.Services.TransactionService
{
    public class GetTransactionsByMachineIdTests
    {


        [Fact]
        public async Task GetTransactionsByMachineIdAsync_ExistingMachine_ReturnsTransactions()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machine = new Machine
            {
                Model = "Coffee Machine",
                StoreId = origin.Id
            };

            context.Machines.Add(machine);
            await context.SaveChangesAsync();

            var transactions = new List<Transaction>
    {
        new Transaction
        {
            OriginId = origin.Id,
            DestinationId = destination.Id,
            Date = new DateOnly(2026, 1, 10),
            MovementType = MovementType.Installation,
            TransactionLines = new List<TransactionLine>
            {
                new TransactionLine { LineId = 1, MachineId = machine.Id }
            }
        },
        new Transaction
        {
            OriginId = origin.Id,
            DestinationId = destination.Id,
            Date = new DateOnly(2026, 2, 10),
            MovementType = MovementType.Installation,
            TransactionLines = new List<TransactionLine>
            {
                new TransactionLine { LineId = 1, MachineId = machine.Id }
            }
        }
    };

            context.Transactions.AddRange(transactions);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            // ACT
            var result = await service.GetTransactionsByMachineIdAsync(machine.Id);

            // ASSERT
            Assert.NotNull(result);
            Assert.Equal(2, result.Count);

            Assert.Contains(result, t => t.Id == transactions[0].Id);
            Assert.Contains(result, t => t.Id == transactions[1].Id);
        }


        [Fact]
        public async Task GetTransactionsByMachineIdAsync_NonExistentMachine_ThrowsNotFoundException()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            // ACT & ASSERT
            await Assert.ThrowsAsync<NotFoundException>(
                () => service.GetTransactionsByMachineIdAsync(999));
        }


        [Fact]
        public async Task GetTransactionsByMachineIdAsync_MachineWithoutTransactions_ReturnsEmptyList()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Test Store" };

            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var machine = new Machine
            {
                Model = "Coffee Machine",
                StoreId = store.Id
            };

            context.Machines.Add(machine);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            // ACT
            var result = await service.GetTransactionsByMachineIdAsync(machine.Id);

            // ASSERT
            Assert.NotNull(result);
            Assert.Empty(result);
        }


        [Fact]
        public async Task GetTransactionsByMachineIdAsync_ReturnsTransactionsInDateOrder()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machine = new Machine
            {
                Model = "Coffee Machine",
                StoreId = origin.Id
            };

            context.Machines.Add(machine);
            await context.SaveChangesAsync();

            var transaction1 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 10),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine.Id }
        }
            };

            var transaction2 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 3, 10),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine.Id }
        }
            };

            var transaction3 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 2, 10),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine.Id }
        }
            };

            context.Transactions.AddRange(transaction1, transaction2, transaction3);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            // ACT
            var result = await service.GetTransactionsByMachineIdAsync(machine.Id);

            // ASSERT
            Assert.NotNull(result);
            Assert.Equal(3, result.Count);

            Assert.Equal(transaction2.Id, result[0].Id); // March
            Assert.Equal(transaction3.Id, result[1].Id); // February
            Assert.Equal(transaction1.Id, result[2].Id); // January
        }


        [Fact]
        public async Task GetTransactionsByMachineIdAsync_ReturnsCorrectTransactionLines()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machine1 = new Machine
            {
                Model = "Coffee Machine",
                StoreId = origin.Id
            };

            var machine2 = new Machine
            {
                Model = "Coffee Grinder",
                StoreId = origin.Id
            };

            context.Machines.AddRange(machine1, machine2);
            await context.SaveChangesAsync();

            var transaction1 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 10),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine1.Id, Notes = "Main machine" },
            new TransactionLine { LineId = 2, MachineId = machine2.Id, Notes = "Grinder" }
        }
            };

            var transaction2 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 2, 10),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine1.Id, Notes = "Replacement" }
        }
            };

            context.Transactions.AddRange(transaction1, transaction2);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            // ACT
            var result = await service.GetTransactionsByMachineIdAsync(machine1.Id);

            // ASSERT
            Assert.NotNull(result);
            Assert.Equal(2, result.Count);

            // First transaction contains both machines.
            var firstTransaction = result.Single(t => t.Id == transaction1.Id);

            Assert.Equal(2, firstTransaction.TransactionLines.Count);
            Assert.Equal(machine1.Id, firstTransaction.TransactionLines[0].MachineId);
            Assert.Equal("Main machine", firstTransaction.TransactionLines[0].Notes);
            Assert.Equal(machine2.Id, firstTransaction.TransactionLines[1].MachineId);
            Assert.Equal("Grinder", firstTransaction.TransactionLines[1].Notes);

            // Second transaction contains only machine1.
            var secondTransaction = result.Single(t => t.Id == transaction2.Id);

            Assert.Single(secondTransaction.TransactionLines);
            Assert.Equal(machine1.Id, secondTransaction.TransactionLines[0].MachineId);
            Assert.Equal("Replacement", secondTransaction.TransactionLines[0].Notes);
        }


    }
}
