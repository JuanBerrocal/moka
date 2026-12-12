using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Moka.Exceptions;
using Moka.Models;
using Moka.Models.Enums;
using Moka.Tests.Infrastructure;
using TransactionServiceClass = Moka.Services.TransactionService;


namespace moka.Tests.Services.TransactionService
{
    public class GetTransactionsByStoreIdTests
    {


        [Fact]
        public async Task GetTransactionsByStoreIdAsync_ExistingStore_ReturnsTransactions()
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
            var result = await service.GetTransactionsByStoreIdAsync(origin.Id);

            // ASSERT
            Assert.NotNull(result);
            Assert.Equal(2, result.Count);

            Assert.Contains(result, t => t.Id == transactions[0].Id);
            Assert.Contains(result, t => t.Id == transactions[1].Id);
        }


        [Fact]
        public async Task GetTransactionsByStoreIdAsync_NonExistentStore_ThrowsNotFoundException()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            // ACT & ASSERT
            await Assert.ThrowsAsync<NotFoundException>(
                () => service.GetTransactionsByStoreIdAsync(999));
        }


        [Fact]
        public async Task GetTransactionsByStoreIdAsync_StoreWithoutTransactions_ReturnsEmptyList()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Empty Store" };

            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            // ACT
            var result = await service.GetTransactionsByStoreIdAsync(store.Id);

            // ASSERT
            Assert.NotNull(result);
            Assert.Empty(result);
        }


        [Fact]
        public async Task GetTransactionsByStoreIdAsync_ReturnsOriginAndDestinationTransactions()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var storeA = new Store { Name = "Store A" };
            var storeB = new Store { Name = "Store B" };
            var storeC = new Store { Name = "Store C" };

            context.Stores.AddRange(storeA, storeB, storeC);
            await context.SaveChangesAsync();

            var machines = new List<Machine>
    {
        new Machine { Model = "Machine 1", StoreId = storeA.Id },
        new Machine { Model = "Machine 2", StoreId = storeB.Id }
    };

            context.Machines.AddRange(machines);
            await context.SaveChangesAsync();

            var transactionFromA = new Transaction
            {
                OriginId = storeA.Id,
                DestinationId = storeB.Id,
                Date = new DateOnly(2026, 1, 10),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machines[0].Id }
        }
            };

            var transactionToA = new Transaction
            {
                OriginId = storeB.Id,
                DestinationId = storeA.Id,
                Date = new DateOnly(2026, 2, 10),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machines[1].Id }
        }
            };

            var unrelatedTransaction = new Transaction
            {
                OriginId = storeB.Id,
                DestinationId = storeC.Id,
                Date = new DateOnly(2026, 3, 10),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machines[1].Id }
        }
            };

            context.Transactions.AddRange(
                transactionFromA,
                transactionToA,
                unrelatedTransaction);

            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            // ACT
            var result = await service.GetTransactionsByStoreIdAsync(storeA.Id);

            // ASSERT
            Assert.NotNull(result);
            Assert.Equal(2, result.Count);

            Assert.Contains(result, t => t.Id == transactionFromA.Id);
            Assert.Contains(result, t => t.Id == transactionToA.Id);

            Assert.DoesNotContain(result, t => t.Id == unrelatedTransaction.Id);
        }


        [Fact]
        public async Task GetTransactionsByStoreIdAsync_DoesNotReturnUnrelatedTransactions()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var requestedStore = new Store { Name = "Requested Store" };
            var origin = new Store { Name = "Other Origin" };
            var destination = new Store { Name = "Other Destination" };

            context.Stores.AddRange(requestedStore, origin, destination);
            await context.SaveChangesAsync();

            var machine = new Machine
            {
                Model = "Coffee Machine",
                StoreId = origin.Id
            };

            context.Machines.Add(machine);
            await context.SaveChangesAsync();

            var unrelatedTransaction = new Transaction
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

            context.Transactions.Add(unrelatedTransaction);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            // ACT
            var result = await service.GetTransactionsByStoreIdAsync(requestedStore.Id);

            // ASSERT
            Assert.NotNull(result);
            Assert.Empty(result);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetTransactionsByStoreIdAsync_InvalidStoreId_ThrowsValidationException(
            int storeId)
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            // Act & Assert
            await Assert.ThrowsAsync<ValidationException>(
                () => service.GetTransactionsByStoreIdAsync(storeId));
        }


        [Fact]
        public async Task GetTransactionsByStoreIdAsync_ReturnsTransactionsInDateAndIdOrder()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store1 = new Store { Name = "Store 1" };
            var store2 = new Store { Name = "Store 2" };

            context.Stores.AddRange(store1, store2);
            await context.SaveChangesAsync();

            var date = new DateOnly(2026, 12, 10);

            var transaction1 = new Transaction
            {
                OriginId = store1.Id,
                DestinationId = store2.Id,
                Date = date.AddDays(-1),
                MovementType = MovementType.Installation
            };

            var transaction2 = new Transaction
            {
                OriginId = store1.Id,
                DestinationId = store2.Id,
                Date = date,
                MovementType = MovementType.Installation
            };

            var transaction3 = new Transaction
            {
                OriginId = store1.Id,
                DestinationId = store2.Id,
                Date = date,
                MovementType = MovementType.Installation
            };

            context.Transactions.AddRange(transaction1, transaction2, transaction3);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            // Act
            var result = await service.GetTransactionsByStoreIdAsync(store1.Id);

            // Assert
            Assert.Equal(3, result.Count);

            Assert.Equal(
                new[] { transaction3.Id, transaction2.Id, transaction1.Id },
                result.Select(t => t.Id));
        }


        [Fact]
        public async Task GetTransactionsByStoreIdAsync_ReturnsTransactionLinesInLineIdOrder()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store1 = new Store { Name = "Store 1" };
            var store2 = new Store { Name = "Store 2" };

            context.Stores.AddRange(store1, store2);
            await context.SaveChangesAsync();

            var machine1 = new Machine
            {
                Model = "Machine 1",
                StoreId = store1.Id
            };

            var machine2 = new Machine
            {
                Model = "Machine 2",
                StoreId = store1.Id
            };

            context.Machines.AddRange(machine1, machine2);
            await context.SaveChangesAsync();

            var transaction = new Transaction
            {
                OriginId = store1.Id,
                DestinationId = store2.Id,
                Date = new DateOnly(2026, 12, 10),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine
            {
                LineId = 2,
                MachineId = machine2.Id
            },
            new TransactionLine
            {
                LineId = 1,
                MachineId = machine1.Id
            }
        }
            };

            context.Transactions.Add(transaction);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            // Act
            var result = await service.GetTransactionsByStoreIdAsync(store1.Id);

            // Assert
            Assert.Single(result);

            Assert.Equal(
                new[] { 1, 2 },
                result[0].TransactionLines.Select(line => line.LineId));
        }

    }
}
