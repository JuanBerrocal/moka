using Microsoft.Extensions.Logging.Abstractions;
using Moka.Models;
using Moka.Tests.Infrastructure;
using System.ComponentModel.DataAnnotations;
using Xunit;

using MachineServiceClass = Moka.Services.MachineService;

namespace Moka.Tests.Services.MachineService
{
    public class GetMachineByIdTests
    {
        [Fact]
        public async Task GetMachineByIdAsync_ExistingMachine_ReturnsMachine()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var machine = new Machine
            {
                Model = "LA MARZOCCO LINEA",
                Serial = "ABC123",
                StoreId = store.Id
            };

            context.Machines.Add(machine);
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var result = await service.GetMachineByIdAsync(machine.Id);

            Assert.NotNull(result);
            Assert.Equal(machine.Id, result.Id);
            Assert.Equal("LA MARZOCCO LINEA", result.Model);
            Assert.Equal("ABC123", result.Serial);
            Assert.Equal(store.Id, result.StoreId);
        }

        [Fact]
        public async Task GetMachineByIdAsync_NonexistentMachine_ReturnsNull()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var result = await service.GetMachineByIdAsync(999);

            Assert.Null(result);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetMachineByIdAsync_InvalidId_ThrowsValidationException(int id)
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            await Assert.ThrowsAsync<ValidationException>(() =>
                service.GetMachineByIdAsync(id));
        }
    }
}