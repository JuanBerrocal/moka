using Microsoft.Extensions.Logging.Abstractions;
using Moka.DTOs;
using Moka.Models;
using Moka.Models.Enums;
using Moka.Tests.Infrastructure;
using TransactionServiceClass = Moka.Services.TransactionService;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;

namespace moka.Tests.Services.TransactionService
{
    public class GetTransactionsTests
    {

        [Fact]
        public async Task GetTransactionsAsync_ReturnsAllTransactions()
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
                Model = "Coffee Machine 1",
                StoreId = origin.Id
            };

            var machine2 = new Machine
            {
                Model = "Coffee Machine 2",
                StoreId = origin.Id
            };

            context.Machines.AddRange(machine1, machine2);
            await context.SaveChangesAsync();

            var transaction1 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = MovementType.Installation,
                Temporary = false,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine
            {
                LineId = 1,
                MachineId = machine1.Id
            }
        }
            };

            var transaction2 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 2, 15),
                MovementType = MovementType.Installation,
                Temporary = true,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine
            {
                LineId = 1,
                MachineId = machine2.Id
            }
        }
            };

            context.Transactions.AddRange(transaction1, transaction2);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto();

            // ACT
            var result = await service.GetTransactionsAsync(filters);

            // ASSERT
            Assert.Equal(2, result.TotalItems);
            Assert.Equal(1, result.Page);
            Assert.Equal(20, result.PageSize);
            Assert.Equal(2, result.Items.Count);

            Assert.Contains(result.Items, t => t.Id == transaction1.Id);
            Assert.Contains(result.Items, t => t.Id == transaction2.Id);

            // Verify that transaction lines are included.
            Assert.All(result.Items, t => Assert.Single(t.TransactionLines));
        }


        [Fact]
        public async Task GetTransactionsAsync_FilterByOriginId_ReturnsMatchingTransactions()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin1 = new Store { Name = "Origin Store 1" };
            var origin2 = new Store { Name = "Origin Store 2" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin1, origin2, destination);
            await context.SaveChangesAsync();

            var machine1 = new Machine
            {
                Model = "Coffee Machine 1",
                StoreId = origin1.Id
            };

            var machine2 = new Machine
            {
                Model = "Coffee Machine 2",
                StoreId = origin1.Id
            };

            var machine3 = new Machine
            {
                Model = "Coffee Machine 3",
                StoreId = origin2.Id
            };

            context.Machines.AddRange(machine1, machine2, machine3);
            await context.SaveChangesAsync();

            var transaction1 = new Transaction
            {
                OriginId = origin1.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine1.Id }
        }
            };

            var transaction2 = new Transaction
            {
                OriginId = origin1.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 2, 15),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine2.Id }
        }
            };

            var transaction3 = new Transaction
            {
                OriginId = origin2.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 3, 15),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine3.Id }
        }
            };

            context.Transactions.AddRange(transaction1, transaction2, transaction3);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                OriginId = origin1.Id
            };

            // ACT
            var result = await service.GetTransactionsAsync(filters);

            // ASSERT
            Assert.Equal(2, result.TotalItems);
            Assert.Equal(2, result.Items.Count);

            Assert.All(result.Items, t => Assert.Equal(origin1.Id, t.OriginId));

            Assert.DoesNotContain(result.Items, t => t.Id == transaction3.Id);
        }


        [Fact]
        public async Task GetTransactionsAsync_FilterByDestinationId_ReturnsMatchingTransactions()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination1 = new Store { Name = "Destination Store 1" };
            var destination2 = new Store { Name = "Destination Store 2" };

            context.Stores.AddRange(origin, destination1, destination2);
            await context.SaveChangesAsync();

            var machine1 = new Machine { Model = "Coffee Machine 1", StoreId = origin.Id };
            var machine2 = new Machine { Model = "Coffee Machine 2", StoreId = origin.Id };
            var machine3 = new Machine { Model = "Coffee Machine 3", StoreId = origin.Id };

            context.Machines.AddRange(machine1, machine2, machine3);
            await context.SaveChangesAsync();

            var transaction1 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination1.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine1.Id }
        }
            };

            var transaction2 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination1.Id,
                Date = new DateOnly(2026, 2, 15),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine2.Id }
        }
            };

            var transaction3 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination2.Id,
                Date = new DateOnly(2026, 3, 15),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine3.Id }
        }
            };

            context.Transactions.AddRange(transaction1, transaction2, transaction3);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                DestinationId = destination1.Id
            };

            // ACT
            var result = await service.GetTransactionsAsync(filters);

            // ASSERT
            Assert.Equal(2, result.TotalItems);
            Assert.Equal(2, result.Items.Count);

            Assert.All(result.Items, t => Assert.Equal(destination1.Id, t.DestinationId));

            Assert.DoesNotContain(result.Items, t => t.Id == transaction3.Id);
        }


        [Fact]
        public async Task GetTransactionsAsync_FilterByMovementType_ReturnsMatchingTransactions()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machine1 = new Machine { Model = "Coffee Machine 1", StoreId = origin.Id };
            var machine2 = new Machine { Model = "Coffee Machine 2", StoreId = origin.Id };
            var machine3 = new Machine { Model = "Coffee Machine 3", StoreId = origin.Id };

            context.Machines.AddRange(machine1, machine2, machine3);
            await context.SaveChangesAsync();

            var validMovementTypes = Enum.GetValues<MovementType>()
                .Where(value => value != MovementType.Unknown)
                .ToArray();

            Assert.True(validMovementTypes.Length >= 2,
                "This test requires at least two valid movement types.");

            var firstMovementType = validMovementTypes[0];
            var secondMovementType = validMovementTypes[1];

            var transaction1 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = firstMovementType,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine1.Id }
        }
            };

            var transaction2 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 2, 15),
                MovementType = firstMovementType,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine2.Id }
        }
            };

            var transaction3 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 3, 15),
                MovementType = secondMovementType,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine3.Id }
        }
            };

            context.Transactions.AddRange(transaction1, transaction2, transaction3);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                MovementType = firstMovementType
            };

            // ACT
            var result = await service.GetTransactionsAsync(filters);

            // ASSERT
            Assert.Equal(2, result.TotalItems);
            Assert.Equal(2, result.Items.Count);

            Assert.All(result.Items,
                t => Assert.Equal(firstMovementType, t.MovementType));

            Assert.DoesNotContain(result.Items, t => t.Id == transaction3.Id);
        }


        [Fact]
        public async Task GetTransactionsAsync_FilterByDateRange_ReturnsMatchingTransactions()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machine1 = new Machine { Model = "Coffee Machine 1", StoreId = origin.Id };
            var machine2 = new Machine { Model = "Coffee Machine 2", StoreId = origin.Id };
            var machine3 = new Machine { Model = "Coffee Machine 3", StoreId = origin.Id };

            context.Machines.AddRange(machine1, machine2, machine3);
            await context.SaveChangesAsync();

            var transaction1 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine1.Id }
        }
            };

            var transaction2 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 2, 15),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine2.Id }
        }
            };

            var transaction3 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 3, 31),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine3.Id }
        }
            };

            context.Transactions.AddRange(transaction1, transaction2, transaction3);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                FromDate = new DateOnly(2026, 2, 1),
                ToDate = new DateOnly(2026, 3, 31)
            };

            // ACT
            var result = await service.GetTransactionsAsync(filters);

            // ASSERT
            Assert.Equal(2, result.TotalItems);
            Assert.Equal(2, result.Items.Count);

            Assert.Contains(result.Items, t => t.Id == transaction2.Id);
            Assert.Contains(result.Items, t => t.Id == transaction3.Id);

            Assert.DoesNotContain(result.Items, t => t.Id == transaction1.Id);
        }


        [Fact]
        public async Task GetTransactionsAsync_FilterByTemporary_ReturnsMatchingTransactions()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machine1 = new Machine { Model = "Coffee Machine 1", StoreId = origin.Id };
            var machine2 = new Machine { Model = "Coffee Machine 2", StoreId = origin.Id };
            var machine3 = new Machine { Model = "Coffee Machine 3", StoreId = origin.Id };

            context.Machines.AddRange(machine1, machine2, machine3);
            await context.SaveChangesAsync();

            var transaction1 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = MovementType.Installation,
                Temporary = true,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine1.Id }
        }
            };

            var transaction2 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 2, 15),
                MovementType = MovementType.Installation,
                Temporary = false,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine2.Id }
        }
            };

            var transaction3 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 3, 15),
                MovementType = MovementType.Installation,
                Temporary = true,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine3.Id }
        }
            };

            context.Transactions.AddRange(transaction1, transaction2, transaction3);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                Temporary = true
            };

            // ACT
            var result = await service.GetTransactionsAsync(filters);

            // ASSERT
            Assert.Equal(2, result.TotalItems);
            Assert.Equal(2, result.Items.Count);

            Assert.All(result.Items, t => Assert.True(t.Temporary));

            Assert.DoesNotContain(result.Items, t => t.Id == transaction2.Id);
        }


        [Fact]
        public async Task GetTransactionsAsync_SortByDateDescending_ReturnsTransactionsInDateOrder()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machine1 = new Machine { Model = "Coffee Machine 1", StoreId = origin.Id };
            var machine2 = new Machine { Model = "Coffee Machine 2", StoreId = origin.Id };
            var machine3 = new Machine { Model = "Coffee Machine 3", StoreId = origin.Id };

            context.Machines.AddRange(machine1, machine2, machine3);
            await context.SaveChangesAsync();

            var transaction1 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine1.Id }
        }
            };

            var transaction2 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 3, 15),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine2.Id }
        }
            };

            var transaction3 = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 2, 15),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine3.Id }
        }
            };

            context.Transactions.AddRange(transaction1, transaction2, transaction3);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                SortBy = "date",
                SortDescending = true
            };

            // ACT
            var result = await service.GetTransactionsAsync(filters);

            // ASSERT
            Assert.Equal(3, result.TotalItems);
            Assert.Equal(3, result.Items.Count);

            Assert.Equal(transaction2.Id, result.Items[0].Id);
            Assert.Equal(transaction3.Id, result.Items[1].Id);
            Assert.Equal(transaction1.Id, result.Items[2].Id);
        }


        [Fact]
        public async Task GetTransactionsAsync_SortByDateAscending_ReturnsTransactionsInDateOrder()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machines = new[]
            {
        new Machine { Model = "Machine 1", StoreId = origin.Id },
        new Machine { Model = "Machine 2", StoreId = origin.Id },
        new Machine { Model = "Machine 3", StoreId = origin.Id }
    };

            context.Machines.AddRange(machines);
            await context.SaveChangesAsync();

            var dates = new[]
            {
        new DateOnly(2026, 3, 15),
        new DateOnly(2026, 1, 15),
        new DateOnly(2026, 2, 15)
    };

            var transactions = machines.Select((machine, index) => new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = dates[index],
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine.Id }
        }
            }).ToList();

            context.Transactions.AddRange(transactions);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                SortBy = "date",
                SortDescending = false
            };

            // ACT
            var result = await service.GetTransactionsAsync(filters);

            // ASSERT
            Assert.Equal(3, result.TotalItems);
            Assert.Equal(3, result.Items.Count);

            Assert.Equal(transactions[1].Id, result.Items[0].Id); // January
            Assert.Equal(transactions[2].Id, result.Items[1].Id); // February
            Assert.Equal(transactions[0].Id, result.Items[2].Id); // March
        }


        [Fact]
        public async Task GetTransactionsAsync_Pagination_ReturnsRequestedPage()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machines = Enumerable.Range(1, 5)
                .Select(i => new Machine
                {
                    Model = $"Machine {i}",
                    StoreId = origin.Id
                })
                .ToList();

            context.Machines.AddRange(machines);
            await context.SaveChangesAsync();

            var transactions = machines.Select((machine, index) => new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, index + 1),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine.Id }
        }
            }).ToList();

            context.Transactions.AddRange(transactions);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                Page = 2,
                PageSize = 2,
                SortBy = "date",
                SortDescending = true
            };

            // ACT
            var result = await service.GetTransactionsAsync(filters);

            // ASSERT
            Assert.Equal(5, result.TotalItems);
            Assert.Equal(2, result.Page);
            Assert.Equal(2, result.PageSize);
            Assert.Equal(2, result.Items.Count);

            // Descending dates: day 5, day 4, day 3, day 2, day 1.
            Assert.Equal(transactions[2].Id, result.Items[0].Id);
            Assert.Equal(transactions[1].Id, result.Items[1].Id);
        }


        [Fact]
        public async Task GetTransactionsAsync_LastPage_ReturnsRemainingTransactions()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machines = Enumerable.Range(1, 5)
                .Select(i => new Machine
                {
                    Model = $"Machine {i}",
                    StoreId = origin.Id
                })
                .ToList();

            context.Machines.AddRange(machines);
            await context.SaveChangesAsync();

            var transactions = machines.Select((machine, index) => new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, index + 1),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine.Id }
        }
            }).ToList();

            context.Transactions.AddRange(transactions);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                Page = 3,
                PageSize = 2,
                SortBy = "date",
                SortDescending = true
            };

            // ACT
            var result = await service.GetTransactionsAsync(filters);

            // ASSERT
            Assert.Equal(5, result.TotalItems);
            Assert.Equal(3, result.Page);
            Assert.Equal(2, result.PageSize);
            Assert.Single(result.Items);

            // The final transaction is January 1.
            Assert.Equal(transactions[0].Id, result.Items[0].Id);
        }


        [Fact]
        public async Task GetTransactionsAsync_PageBeyondAvailableResults_ReturnsEmptyList()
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

            context.Transactions.Add(new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine.Id }
        }
            });

            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                Page = 2,
                PageSize = 2,
                SortBy = "date",
                SortDescending = true
            };

            // ACT
            var result = await service.GetTransactionsAsync(filters);

            // ASSERT
            Assert.Equal(1, result.TotalItems);
            Assert.Equal(2, result.Page);
            Assert.Equal(2, result.PageSize);
            Assert.Empty(result.Items);
        }


        [Fact]
        public async Task GetTransactionsAsync_SortByIdDescending_ReturnsTransactionsInIdOrder()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machines = Enumerable.Range(1, 3)
                .Select(i => new Machine
                {
                    Model = $"Machine {i}",
                    StoreId = origin.Id
                })
                .ToList();

            context.Machines.AddRange(machines);
            await context.SaveChangesAsync();

            var transactions = machines.Select((machine, index) => new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, index + 1),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine.Id }
        }
            }).ToList();

            context.Transactions.AddRange(transactions);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                SortBy = "id",
                SortDescending = true
            };

            // ACT
            var result = await service.GetTransactionsAsync(filters);

            // ASSERT
            Assert.Equal(3, result.TotalItems);
            Assert.Equal(3, result.Items.Count);

            Assert.Equal(transactions[2].Id, result.Items[0].Id);
            Assert.Equal(transactions[1].Id, result.Items[1].Id);
            Assert.Equal(transactions[0].Id, result.Items[2].Id);
        }


        [Fact]
        public async Task GetTransactionsAsync_SortByDocumentNumberAscending_ReturnsTransactionsInOrder()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machines = Enumerable.Range(1, 3)
                .Select(i => new Machine
                {
                    Model = $"Machine {i}",
                    StoreId = origin.Id
                })
                .ToList();

            context.Machines.AddRange(machines);
            await context.SaveChangesAsync();

            // Deliberately insert document numbers out of order.
            var documentNumbers = new[] { "DOC-300", "DOC-100", "DOC-200" };

            var transactions = machines.Select((machine, index) => new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, index + 1),
                DocumentNumber = documentNumbers[index],
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine.Id }
        }
            }).ToList();

            context.Transactions.AddRange(transactions);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                SortBy = "documentnumber",
                SortDescending = false
            };

            // ACT
            var result = await service.GetTransactionsAsync(filters);

            // ASSERT
            Assert.Equal(3, result.TotalItems);
            Assert.Equal(3, result.Items.Count);

            Assert.Equal(transactions[1].Id, result.Items[0].Id); // DOC-100
            Assert.Equal(transactions[2].Id, result.Items[1].Id); // DOC-200
            Assert.Equal(transactions[0].Id, result.Items[2].Id); // DOC-300
        }


        [Fact]
        public async Task GetTransactionsAsync_SortByMovementTypeAscending_ReturnsTransactionsInOrder()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machines = Enumerable.Range(1, 3)
                .Select(i => new Machine
                {
                    Model = $"Machine {i}",
                    StoreId = origin.Id
                })
                .ToList();

            context.Machines.AddRange(machines);
            await context.SaveChangesAsync();

            var movementTypes = Enum.GetValues<MovementType>()
                .Where(value => value != MovementType.Unknown)
                .Distinct()
                .Take(3)
                .ToArray();

            var transactions = machines.Select((machine, index) => new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, index + 1),
                MovementType = movementTypes[2 - index],
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine.Id }
        }
            }).ToList();

            context.Transactions.AddRange(transactions);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                SortBy = "movementtype",
                SortDescending = false
            };

            // ACT
            var result = await service.GetTransactionsAsync(filters);

            // ASSERT
            Assert.Equal(3, result.TotalItems);
            Assert.Equal(3, result.Items.Count);

            Assert.Equal(transactions[2].Id, result.Items[0].Id);
            Assert.Equal(transactions[1].Id, result.Items[1].Id);
            Assert.Equal(transactions[0].Id, result.Items[2].Id);
        }


        [Fact]
        public async Task GetTransactionsAsync_SortByOriginIdAscending_ReturnsTransactionsInOrder()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origins = Enumerable.Range(1, 3)
                .Select(i => new Store { Name = $"Origin Store {i}" })
                .ToList();

            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origins);
            context.Stores.Add(destination);
            await context.SaveChangesAsync();

            var machines = origins.Select((store, index) => new Machine
            {
                Model = $"Machine {index + 1}",
                StoreId = store.Id
            }).ToList();

            context.Machines.AddRange(machines);
            await context.SaveChangesAsync();

            // Insert transactions in reverse origin-ID order.
            var transactions = machines.Select((machine, index) => new Transaction
            {
                OriginId = origins[2 - index].Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, index + 1),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine.Id }
        }
            }).ToList();

            context.Transactions.AddRange(transactions);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                SortBy = "originid",
                SortDescending = false
            };

            // ACT
            var result = await service.GetTransactionsAsync(filters);

            // ASSERT
            Assert.Equal(3, result.TotalItems);
            Assert.Equal(3, result.Items.Count);

            Assert.Equal(origins[0].Id, result.Items[0].OriginId);
            Assert.Equal(origins[1].Id, result.Items[1].OriginId);
            Assert.Equal(origins[2].Id, result.Items[2].OriginId);
        }


        [Fact]
        public async Task GetTransactionsAsync_SortByDestinationIdAscending_ReturnsTransactionsInOrder()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };

            var destinations = Enumerable.Range(1, 3)
                .Select(i => new Store { Name = $"Destination Store {i}" })
                .ToList();

            context.Stores.Add(origin);
            context.Stores.AddRange(destinations);
            await context.SaveChangesAsync();

            var machines = destinations.Select((store, index) => new Machine
            {
                Model = $"Machine {index + 1}",
                StoreId = origin.Id
            }).ToList();

            context.Machines.AddRange(machines);
            await context.SaveChangesAsync();

            // Insert transactions in reverse destination-ID order.
            var transactions = machines.Select((machine, index) => new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destinations[2 - index].Id,
                Date = new DateOnly(2026, 1, index + 1),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine.Id }
        }
            }).ToList();

            context.Transactions.AddRange(transactions);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                SortBy = "destinationid",
                SortDescending = false
            };

            // ACT
            var result = await service.GetTransactionsAsync(filters);

            // ASSERT
            Assert.Equal(3, result.TotalItems);
            Assert.Equal(3, result.Items.Count);

            Assert.Equal(destinations[0].Id, result.Items[0].DestinationId);
            Assert.Equal(destinations[1].Id, result.Items[1].DestinationId);
            Assert.Equal(destinations[2].Id, result.Items[2].DestinationId);
        }


        [Fact]
        public async Task GetTransactionsAsync_DefaultSorting_ReturnsTransactionsByDateDescending()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machines = Enumerable.Range(1, 3)
                .Select(i => new Machine
                {
                    Model = $"Machine {i}",
                    StoreId = origin.Id
                })
                .ToList();

            context.Machines.AddRange(machines);
            await context.SaveChangesAsync();

            var dates = new[]
            {
        new DateOnly(2026, 1, 10),
        new DateOnly(2026, 3, 10),
        new DateOnly(2026, 2, 10)
    };

            var transactions = machines.Select((machine, index) => new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = dates[index],
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machine.Id }
        }
            }).ToList();

            context.Transactions.AddRange(transactions);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            // No sorting options explicitly supplied.
            var filters = new TransactionQueryDto();

            // ACT
            var result = await service.GetTransactionsAsync(filters);

            // ASSERT
            Assert.Equal(3, result.TotalItems);
            Assert.Equal(3, result.Items.Count);

            Assert.Equal(transactions[1].Id, result.Items[0].Id); // March
            Assert.Equal(transactions[2].Id, result.Items[1].Id); // February
            Assert.Equal(transactions[0].Id, result.Items[2].Id); // January
        }


        [Fact]
        public async Task GetTransactionsAsync_FromDateAfterToDate_ThrowsValidationException()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                FromDate = new DateOnly(2026, 3, 1),
                ToDate = new DateOnly(2026, 2, 1)
            };

            // ACT & ASSERT
            await Assert.ThrowsAsync<ValidationException>(
                () => service.GetTransactionsAsync(filters));
        }


        [Fact]
        public async Task GetTransactionsAsync_InvalidOriginId_ThrowsValidationException()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                OriginId = 0
            };

            // ACT & ASSERT
            await Assert.ThrowsAsync<ValidationException>(
                () => service.GetTransactionsAsync(filters));
        }

        [Fact]
        public async Task GetTransactionsAsync_InvalidDestinationId_ThrowsValidationException()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                DestinationId = 0
            };

            // ACT & ASSERT
            await Assert.ThrowsAsync<ValidationException>(
                () => service.GetTransactionsAsync(filters));
        }


        [Fact]
        public async Task GetTransactionsAsync_UnknownMovementType_ThrowsValidationException()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                MovementType = MovementType.Unknown
            };

            // ACT & ASSERT
            await Assert.ThrowsAsync<ValidationException>(
                () => service.GetTransactionsAsync(filters));
        }


        [Fact]
        public async Task GetTransactionsAsync_UndefinedMovementType_ThrowsValidationException()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                MovementType = (MovementType)999
            };

            // ACT & ASSERT
            await Assert.ThrowsAsync<ValidationException>(
                () => service.GetTransactionsAsync(filters));
        }


        [Fact]
        public async Task GetTransactionsAsync_NegativeOriginId_ThrowsValidationException()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                OriginId = -1
            };

            // ACT & ASSERT
            await Assert.ThrowsAsync<ValidationException>(
                () => service.GetTransactionsAsync(filters));
        }


        [Fact]
        public async Task GetTransactionsAsync_NegativeDestinationId_ThrowsValidationException()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var filters = new TransactionQueryDto
            {
                DestinationId = -1
            };

            // ACT & ASSERT
            await Assert.ThrowsAsync<ValidationException>(
                () => service.GetTransactionsAsync(filters));
        }
    }
}
