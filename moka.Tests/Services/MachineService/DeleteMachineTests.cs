
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moka.Data;
using Moka.Exceptions;
using Moka.Models;
using Moka.Models.Enums;
using Moka.Tests.Infrastructure;
using System.ComponentModel.DataAnnotations;
using MachineServiceClass = Moka.Services.MachineService;

public class DeleteMachineTests
{
    [Fact]
    public async Task DeleteMachineAsync_ValidId_DeletesMachine()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        await using var context = database.CreateContext();

        var service = new MachineServiceClass(
            context,
            NullLogger<MachineServiceClass>.Instance);

        var store = new Store { Name = "STORE 1" };
        context.Stores.Add(store);
        await context.SaveChangesAsync();

        var machine = new Machine
        {
            Model = "TEST MACHINE",
            StoreId = store.Id,
            Type = MachineType.Machine,
            State = MachineState.Ready
        };

        context.Machines.Add(machine);
        await context.SaveChangesAsync();

        var machineId = machine.Id;

        // Act
        await service.DeleteMachineAsync(machineId);

        // Assert
        var deletedMachine = await context.Machines
            .FirstOrDefaultAsync(m => m.Id == machineId);

        Assert.Null(deletedMachine);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task DeleteMachineAsync_InvalidId_ThrowsValidationException(int id)
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        await using var context = database.CreateContext();

        var service = new MachineServiceClass(
            context,
            NullLogger<MachineServiceClass>.Instance);

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(
            () => service.DeleteMachineAsync(id));
    }

    [Fact]
    public async Task DeleteMachineAsync_NonExistingMachine_ThrowsNotFoundException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        await using var context = database.CreateContext();

        var service = new MachineServiceClass(
            context,
            NullLogger<MachineServiceClass>.Instance);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(
            () => service.DeleteMachineAsync(999));
    }

    [Fact]
    public async Task DeleteMachineAsync_MachineWithTransactionHistory_ThrowsConflictException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        await using var context = database.CreateContext();

        var service = new MachineServiceClass(
            context,
            NullLogger<MachineServiceClass>.Instance);

        var store = new Store { Name = "STORE 1" };
        context.Stores.Add(store);
        await context.SaveChangesAsync();

        var machine = new Machine
        {
            Model = "TEST MACHINE",
            StoreId = store.Id
        };

        context.Machines.Add(machine);
        await context.SaveChangesAsync();

        var transaction = new Transaction
        {
            OriginId = store.Id,
            DestinationId = store.Id,
            Date = new DateOnly(2026, 1, 15),
            MovementType = MovementType.Transfer
        };

        context.Transactions.Add(transaction);
        await context.SaveChangesAsync();

        var transactionLine = new TransactionLine
        {
            TransactionId = transaction.Id,
            LineId = 1,
            MachineId = machine.Id
        };

        context.TransactionLines.Add(transactionLine);
        await context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(
            () => service.DeleteMachineAsync(machine.Id));
    }

    [Fact]
    public async Task DeleteMachineAsync_MachineWithTransactionHistory_DoesNotDeleteMachine()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        await using var context = database.CreateContext();

        var service = new MachineServiceClass(
            context,
            NullLogger<MachineServiceClass>.Instance);

        var store = new Store { Name = "STORE 1" };
        context.Stores.Add(store);
        await context.SaveChangesAsync();

        var machine = new Machine
        {
            Model = "TEST MACHINE",
            StoreId = store.Id
        };

        context.Machines.Add(machine);
        await context.SaveChangesAsync();

        var transaction = new Transaction
        {
            OriginId = store.Id,
            DestinationId = store.Id,
            Date = new DateOnly(2026, 1, 15),
            MovementType = MovementType.Transfer
        };

        context.Transactions.Add(transaction);
        await context.SaveChangesAsync();

        context.TransactionLines.Add(new TransactionLine
        {
            TransactionId = transaction.Id,
            LineId = 1,
            MachineId = machine.Id
        });

        await context.SaveChangesAsync();

        var machineId = machine.Id;

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(
            () => service.DeleteMachineAsync(machineId));

        var existingMachine = await context.Machines
            .FirstOrDefaultAsync(m => m.Id == machineId);

        Assert.NotNull(existingMachine);
    }
}
