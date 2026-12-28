
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moka.Data;
using Moka.DTOs;
using Moka.Exceptions;
using Moka.Models;
using Moka.Models.Enums;
using Moka.Tests.Infrastructure;
using System.ComponentModel.DataAnnotations;
using MachineServiceClass = Moka.Services.MachineService;

public class UpdateMachineTests
{
    [Fact]
    public async Task UpdateMachineAsync_ValidData_UpdatesMachine()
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
            Model = "OLD MODEL",
            StoreId = store.Id,
            Type = MachineType.Machine,
            State = MachineState.Ready
        };

        context.Machines.Add(machine);
        await context.SaveChangesAsync();
        var rowVersion = machine.RowVersion.ToArray();

        var dto = new UpdateMachineDto
        {
            Model = "new model",
            Serial = " serial-123 ",
            SapCode = " sap123 ",
            Asset = " asset01 ",
            Type = MachineType.Grinder,
            PurchaseDate = new DateOnly(2025, 5, 10),
            State = MachineState.NeedsReview,
            Assignment = " client 1 ",
            IsExternal = true,
            Notes = " Updated notes ",
            RowVersion = rowVersion
        };

        // Act
        await service.UpdateMachineAsync(machine.Id, dto);

        // Assert
        var updated = await context.Machines.FindAsync(machine.Id);

        Assert.NotNull(updated);
        Assert.Equal("NEW MODEL", updated.Model);
        Assert.Equal("SERIAL-123", updated.Serial);
        Assert.Equal("SAP123", updated.SapCode);
        Assert.Equal("ASSET01", updated.Asset);
        Assert.Equal(MachineType.Grinder, updated.Type);
        Assert.Equal(new DateOnly(2025, 5, 10), updated.PurchaseDate);
        Assert.Equal(MachineState.NeedsReview, updated.State);
        Assert.Equal("CLIENT 1", updated.Assignment);
        Assert.True(updated.IsExternal);
        Assert.Equal("Updated notes", updated.Notes);
    }

    [Fact]
    public async Task UpdateMachineAsync_NullDto_ThrowsValidationException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        await using var context = database.CreateContext();

        var service = new MachineServiceClass(
            context,
            NullLogger<MachineServiceClass>.Instance);

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(
            () => service.UpdateMachineAsync(1, null!));
    }

    [Fact]
    public async Task UpdateMachineAsync_EmptyModel_ThrowsValidationException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        await using var context = database.CreateContext();

        var service = new MachineServiceClass(
            context,
            NullLogger<MachineServiceClass>.Instance);

        var dto = new UpdateMachineDto
        {
            Model = " "
        };

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(
            () => service.UpdateMachineAsync(1, dto));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task UpdateMachineAsync_InvalidId_ThrowsValidationException(int id)
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        await using var context = database.CreateContext();

        var service = new MachineServiceClass(
            context,
            NullLogger<MachineServiceClass>.Instance);

        var dto = new UpdateMachineDto
        {
            Model = "VALID MODEL"
        };

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(
            () => service.UpdateMachineAsync(id, dto));
    }

    [Fact]
    public async Task UpdateMachineAsync_NonExistingMachine_ThrowsNotFoundException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        await using var context = database.CreateContext();

        var service = new MachineServiceClass(
            context,
            NullLogger<MachineServiceClass>.Instance);

        var dto = new UpdateMachineDto
        {
            Model = "VALID MODEL"
        };

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(
            () => service.UpdateMachineAsync(999, dto));
    }

    [Fact]
    public async Task UpdateMachineAsync_NullOptionalFields_SetsFieldsToNull()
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
            Model = "OLD MODEL",
            Serial = "OLD SERIAL",
            SapCode = "OLD SAP",
            Asset = "OLD ASSET",
            Assignment = "OLD CLIENT",
            Notes = "Old notes",
            StoreId = store.Id
        };

        context.Machines.Add(machine);
        await context.SaveChangesAsync();
        var rowVersion = machine.RowVersion.ToArray();

        var dto = new UpdateMachineDto
        {
            Model = "NEW MODEL",
            Serial = null,
            SapCode = null,
            Asset = null,
            Assignment = null,
            Notes = null,
            RowVersion = rowVersion
        };

        // Act
        await service.UpdateMachineAsync(machine.Id, dto);

        // Assert
        var updated = await context.Machines.FindAsync(machine.Id);

        Assert.NotNull(updated);
        Assert.Null(updated.Serial);
        Assert.Null(updated.SapCode);
        Assert.Null(updated.Asset);
        Assert.Null(updated.Assignment);
        Assert.Null(updated.Notes);
    }

    [Fact]
    public async Task UpdateMachineAsync_WhitespaceOptionalFields_SetsFieldsToNull()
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
            Model = "OLD MODEL",
            StoreId = store.Id
        };

        context.Machines.Add(machine);
        await context.SaveChangesAsync();

        var rowVersion = machine.RowVersion.ToArray();

        var dto = new UpdateMachineDto
        {
            Model = "NEW MODEL",
            Serial = " ",
            SapCode = " ",
            Asset = " ",
            Assignment = " ",
            Notes = " ",
            RowVersion = rowVersion
        };

        // Act
        await service.UpdateMachineAsync(machine.Id, dto);

        // Assert
        var updated = await context.Machines.FindAsync(machine.Id);

        Assert.NotNull(updated);
        Assert.Null(updated.Serial);
        Assert.Null(updated.SapCode);
        Assert.Null(updated.Asset);
        Assert.Null(updated.Assignment);
        Assert.Equal(string.Empty, updated.Notes);
    }

    [Fact]
    public async Task UpdateMachineAsync_NullPurchaseDate_ResetsPurchaseDate()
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
            Model = "OLD MODEL",
            PurchaseDate = new DateOnly(2024, 1, 15),
            StoreId = store.Id
        };

        context.Machines.Add(machine);
        await context.SaveChangesAsync();
        var rowVersion = machine.RowVersion.ToArray();

        var dto = new UpdateMachineDto
        {
            Model = "NEW MODEL",
            PurchaseDate = null,
            RowVersion = rowVersion
        };

        // Act
        await service.UpdateMachineAsync(machine.Id, dto);

        // Assert
        var updated = await context.Machines.FindAsync(machine.Id);

        Assert.NotNull(updated);
        Assert.Null(updated.PurchaseDate);
    }

    [Fact]
    public async Task UpdateMachineAsync_NewPurchaseDate_UpdatesPurchaseDate()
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
            Model = "OLD MODEL",
            PurchaseDate = new DateOnly(2024, 1, 15),
            StoreId = store.Id
        };

        context.Machines.Add(machine);
        await context.SaveChangesAsync();
        var rowVersion = machine.RowVersion.ToArray();

        var newPurchaseDate = new DateOnly(2025, 6, 20);

        var dto = new UpdateMachineDto
        {
            Model = "NEW MODEL",
            PurchaseDate = newPurchaseDate,
            RowVersion = rowVersion
        };

        // Act
        await service.UpdateMachineAsync(machine.Id, dto);

        // Assert
        var updated = await context.Machines.FindAsync(machine.Id);

        Assert.NotNull(updated);
        Assert.Equal(newPurchaseDate, updated.PurchaseDate);
    }

    [Fact]
    public async Task UpdateMachineAsync_ValidData_DoesNotChangeStoreId()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        await using var context = database.CreateContext();

        var service = new MachineServiceClass(
            context,
            NullLogger<MachineServiceClass>.Instance);

        var originStore = new Store { Name = "STORE 1" };
        var anotherStore = new Store { Name = "STORE 2" };

        context.Stores.AddRange(originStore, anotherStore);
        await context.SaveChangesAsync();

        var machine = new Machine
        {
            Model = "OLD MODEL",
            StoreId = originStore.Id
        };

        context.Machines.Add(machine);
        await context.SaveChangesAsync();
        var rowVersion = machine.RowVersion.ToArray();

        var originalStoreId = machine.StoreId;

        var dto = new UpdateMachineDto
        {
            Model = "NEW MODEL",
            Type = MachineType.Grinder,
            State = MachineState.Ready,
            RowVersion = rowVersion
        };

        // Act
        await service.UpdateMachineAsync(machine.Id, dto);

        // Assert
        var updated = await context.Machines.FindAsync(machine.Id);

        Assert.NotNull(updated);
        Assert.Equal(originalStoreId, updated.StoreId);
        Assert.NotEqual(anotherStore.Id, updated.StoreId);
    }

    [Fact]
    public async Task UpdateMachineAsync_InvalidMachineType_ThrowsValidationException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        await using var context = database.CreateContext();

        var service = new MachineServiceClass(
            context,
            NullLogger<MachineServiceClass>.Instance);

        var dto = new UpdateMachineDto
        {
            Model = "VALID MODEL",
            Type = (MachineType)999
        };

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(
            () => service.UpdateMachineAsync(1, dto));
    }

    [Fact]
    public async Task UpdateMachineAsync_InvalidMachineState_ThrowsValidationException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        await using var context = database.CreateContext();

        var service = new MachineServiceClass(
            context,
            NullLogger<MachineServiceClass>.Instance);

        var dto = new UpdateMachineDto
        {
            Model = "VALID MODEL",
            State = (MachineState)999
        };

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(
            () => service.UpdateMachineAsync(1, dto));
    }

    [Fact]
    public async Task UpdateMachineAsync_UnknownMachineType_IsAccepted()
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
            Model = "OLD MODEL",
            StoreId = store.Id
        };

        context.Machines.Add(machine);
        await context.SaveChangesAsync();
        var rowVersion = machine.RowVersion.ToArray();

        var dto = new UpdateMachineDto
        {
            Model = "NEW MODEL",
            Type = MachineType.Unknown,
            RowVersion = rowVersion
        };

        // Act
        await service.UpdateMachineAsync(machine.Id, dto);

        // Assert
        var updated = await context.Machines.FindAsync(machine.Id);

        Assert.NotNull(updated);
        Assert.Equal(MachineType.Unknown, updated.Type);
    }

    [Fact]
    public async Task UpdateMachineAsync_UnknownMachineState_IsAccepted()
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
            Model = "OLD MODEL",
            StoreId = store.Id
        };

        context.Machines.Add(machine);
        await context.SaveChangesAsync();
        var rowVersion = machine.RowVersion.ToArray();

        var dto = new UpdateMachineDto
        {
            Model = "NEW MODEL",
            State = MachineState.Unknown,
            RowVersion = rowVersion
        };

        // Act
        await service.UpdateMachineAsync(machine.Id, dto);

        // Assert
        var updated = await context.Machines.FindAsync(machine.Id);

        Assert.NotNull(updated);
        Assert.Equal(MachineState.Unknown, updated.State);
    }

    [Fact]
    public async Task UpdateMachineAsync_ValidData_PersistsAllFields()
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
            Model = "OLD MODEL",
            StoreId = store.Id
        };

        context.Machines.Add(machine);
        await context.SaveChangesAsync();
        var rowVersion = machine.RowVersion.ToArray();

        var dto = new UpdateMachineDto
        {
            Model = "updated model",
            Serial = "serial-999",
            SapCode = "sap999",
            Asset = "asset99",
            Type = MachineType.Vending,
            PurchaseDate = new DateOnly(2026, 3, 15),
            State = MachineState.Useless,
            Assignment = "client 99",
            IsExternal = true,
            Notes = "Persistent notes",
            RowVersion = rowVersion
        };

        // Act
        await service.UpdateMachineAsync(machine.Id, dto);

        // Clear tracked entities to force a fresh database read.
        context.ChangeTracker.Clear();

        var updated = await context.Machines
            .FirstOrDefaultAsync(m => m.Id == machine.Id);

        // Assert
        Assert.NotNull(updated);
        Assert.Equal("UPDATED MODEL", updated.Model);
        Assert.Equal("SERIAL-999", updated.Serial);
        Assert.Equal("SAP999", updated.SapCode);
        Assert.Equal("ASSET99", updated.Asset);
        Assert.Equal(MachineType.Vending, updated.Type);
        Assert.Equal(new DateOnly(2026, 3, 15), updated.PurchaseDate);
        Assert.Equal(MachineState.Useless, updated.State);
        Assert.Equal("CLIENT 99", updated.Assignment);
        Assert.True(updated.IsExternal);
        Assert.Equal("Persistent notes", updated.Notes);
    }
}
