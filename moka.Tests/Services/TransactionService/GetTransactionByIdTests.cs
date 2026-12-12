using Microsoft.Extensions.Logging.Abstractions;
using Moka.Models;
using Moka.Models.Enums;
using Moka.Tests.Infrastructure;
using TransactionServiceClass = Moka.Services.TransactionService;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace moka.Tests.Services.TransactionService
{
    public class GetTransactionByIdTests
    {


        [Fact]
        public async Task GetTransactionByIdAsync_ExistingId_ReturnsTransaction()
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

            var transaction = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = MovementType.Installation,
                DocumentNumber = "DOC-001",
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine
            {
                LineId = 1,
                MachineId = machine.Id,
                Notes = "Test line"
            }
        }
            };

            context.Transactions.Add(transaction);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            // ACT
            var result = await service.GetTransactionByIdAsync(transaction.Id);

            // ASSERT
            Assert.NotNull(result);
            Assert.Equal(transaction.Id, result.Id);
            Assert.Equal(origin.Id, result.OriginId);
            Assert.Equal(destination.Id, result.DestinationId);
            Assert.Equal(new DateOnly(2026, 1, 15), result.Date);
            Assert.Equal("DOC-001", result.DocumentNumber);
            Assert.Single(result.TransactionLines);
            Assert.Equal(machine.Id, result.TransactionLines[0].MachineId);
        }


        [Fact]
        public async Task GetTransactionByIdAsync_NonExistentId_ReturnsNull()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            // ACT
            var result = await service.GetTransactionByIdAsync(999);

            // ASSERT
            Assert.Null(result);
        }


        [Fact]
        public async Task GetTransactionByIdAsync_TransactionWithMultipleLines_ReturnsAllLines()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machines = new List<Machine>
    {
        new Machine { Model = "Coffee Machine", StoreId = origin.Id },
        new Machine { Model = "Coffee Grinder 1", StoreId = origin.Id },
        new Machine { Model = "Coffee Grinder 2", StoreId = origin.Id }
    };

            context.Machines.AddRange(machines);
            await context.SaveChangesAsync();

            var transaction = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 1, MachineId = machines[0].Id },
            new TransactionLine { LineId = 2, MachineId = machines[1].Id },
            new TransactionLine { LineId = 3, MachineId = machines[2].Id }
        }
            };

            context.Transactions.Add(transaction);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            // ACT
            var result = await service.GetTransactionByIdAsync(transaction.Id);

            // ASSERT
            Assert.NotNull(result);
            Assert.Equal(3, result.TransactionLines.Count);

            Assert.Contains(result.TransactionLines,
                line => line.MachineId == machines[0].Id);

            Assert.Contains(result.TransactionLines,
                line => line.MachineId == machines[1].Id);

            Assert.Contains(result.TransactionLines,
                line => line.MachineId == machines[2].Id);
        }


        [Fact]
        public async Task GetTransactionByIdAsync_ReturnsLinesOrderedByLineId()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machines = new List<Machine>
    {
        new Machine { Model = "Machine 1", StoreId = origin.Id },
        new Machine { Model = "Machine 2", StoreId = origin.Id },
        new Machine { Model = "Machine 3", StoreId = origin.Id }
    };

            context.Machines.AddRange(machines);
            await context.SaveChangesAsync();

            var transaction = new Transaction
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = MovementType.Installation,
                TransactionLines = new List<TransactionLine>
        {
            new TransactionLine { LineId = 3, MachineId = machines[2].Id },
            new TransactionLine { LineId = 1, MachineId = machines[0].Id },
            new TransactionLine { LineId = 2, MachineId = machines[1].Id }
        }
            };

            context.Transactions.Add(transaction);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            // ACT
            var result = await service.GetTransactionByIdAsync(transaction.Id);

            // ASSERT
            Assert.NotNull(result);
            Assert.Equal(3, result.TransactionLines.Count);

            Assert.Equal(1, result.TransactionLines[0].LineId);
            Assert.Equal(2, result.TransactionLines[1].LineId);
            Assert.Equal(3, result.TransactionLines[2].LineId);
        }


    }
}
