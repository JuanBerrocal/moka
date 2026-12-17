
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moka.Data;
using Moka.Exceptions;
using Moka.Models;
using Moka.Models.Enums;
using Moka.Tests.Infrastructure;
using System.ComponentModel.DataAnnotations;
using MachineServiceClass = Moka.Services.MachineService;

public class GetMachinesByStoreIdTests
{
    [Fact]
    public async Task GetMachinesByStoreIdAsync_ValidStoreId_ReturnsMachines()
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

        var machines = new List<Machine>
        {
            new Machine
            {
                Model = "MACHINE A",
                StoreId = store.Id,
                Type = MachineType.Machine,
                State = MachineState.Ready
            },
            new Machine
            {
                Model = "MACHINE B",
                StoreId = store.Id,
                Type = MachineType.Grinder,
                State = MachineState.NeedsReview
            }
        };

        context.Machines.AddRange(machines);
        await context.SaveChangesAsync();

        // Act
        var result = await service.GetMachinesByStoreIdAsync(store.Id);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal("MACHINE A", result[0].Model);
        Assert.Equal("MACHINE B", result[1].Model);
        Assert.All(result, m => Assert.Equal(store.Id, m.StoreId));
    }

    [Fact]
    public async Task GetMachinesByStoreIdAsync_StoreWithoutMachines_ReturnsEmptyList()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        await using var context = database.CreateContext();

        var service = new MachineServiceClass(
            context,
            NullLogger<MachineServiceClass>.Instance);

        var store = new Store { Name = "EMPTY STORE" };
        context.Stores.Add(store);
        await context.SaveChangesAsync();

        // Act
        var result = await service.GetMachinesByStoreIdAsync(store.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetMachinesByStoreIdAsync_InvalidStoreId_ThrowsValidationException(
        int storeId)
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        await using var context = database.CreateContext();

        var service = new MachineServiceClass(
            context,
            NullLogger<MachineServiceClass>.Instance);

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(
            () => service.GetMachinesByStoreIdAsync(storeId));
    }

    [Fact]
    public async Task GetMachinesByStoreIdAsync_NonExistingStore_ThrowsNotFoundException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        await using var context = database.CreateContext();

        var service = new MachineServiceClass(
            context,
            NullLogger<MachineServiceClass>.Instance);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(
            () => service.GetMachinesByStoreIdAsync(999));
    }

    [Fact]
    public async Task GetMachinesByStoreIdAsync_MultipleStores_ReturnsOnlyMachinesFromRequestedStore()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        await using var context = database.CreateContext();

        var service = new MachineServiceClass(
            context,
            NullLogger<MachineServiceClass>.Instance);

        var store1 = new Store { Name = "STORE 1" };
        var store2 = new Store { Name = "STORE 2" };

        context.Stores.AddRange(store1, store2);
        await context.SaveChangesAsync();

        context.Machines.AddRange(
            new Machine
            {
                Model = "MACHINE A",
                StoreId = store1.Id
            },
            new Machine
            {
                Model = "MACHINE B",
                StoreId = store1.Id
            },
            new Machine
            {
                Model = "MACHINE C",
                StoreId = store2.Id
            });

        await context.SaveChangesAsync();

        // Act
        var result = await service.GetMachinesByStoreIdAsync(store1.Id);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.All(result, m => Assert.Equal(store1.Id, m.StoreId));
        Assert.DoesNotContain(result, m => m.Model == "MACHINE C");
    }
}
