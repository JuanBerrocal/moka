
using Microsoft.Extensions.DependencyInjection;
using Moka.Data;
using Moka.DTOs;
using Moka.Models;
using Moka.Models.Enums;
using Moka.Tests.Infrastructure;
using System.Net;
using System.Net.Http.Json;

namespace Moka.Tests.Controllers
{
    public class MachinesControllerTests
    {
        [Fact]
        public async Task GetMachines_ReturnsOk_WhenDatabaseIsEmpty()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();

            await factory.InitializeDatabaseAsync();

            using var client = factory.CreateClient();

            // Act
            var response = await client.GetAsync("/api/Machines");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }


        [Fact]
        public async Task GetMachines_ReturnsMachines_WhenDatabaseContainsMachines()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            int machineId;

            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<MokaDbContext>();

                var store = new Store { Name = "Test Store" };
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

                machineId = machine.Id;
            }

            using var client = factory.CreateClient();

            // Act
            var response = await client.GetAsync("/api/Machines");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var result = await response.Content
                .ReadFromJsonAsync<PagedResult<MachineDto>>();

            Assert.NotNull(result);
            Assert.Contains(result.Items, m => m.Id == machineId);
        }

        [Fact]
        public async Task GetMachineById_ReturnsMachine_WhenMachineExists()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            int machineId;

            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<MokaDbContext>();

                var store = new Store { Name = "Test Store" };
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

                machineId = machine.Id;
            }

            using var client = factory.CreateClient();

            // Act
            var response = await client.GetAsync($"/api/Machines/{machineId}");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var result = await response.Content.ReadFromJsonAsync<MachineDto>();

            Assert.NotNull(result);
            Assert.Equal(machineId, result.Id);
            Assert.Equal("TEST MACHINE", result.Model);
        }

        [Fact]
        public async Task GetMachineById_ReturnsNotFound_WhenMachineDoesNotExist()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            using var client = factory.CreateClient();

            // Act
            var response = await client.GetAsync("/api/Machines/999");

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task CreateMachine_ReturnsCreated_WhenDataIsValid()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            int storeId;

            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<MokaDbContext>();

                var store = new Store { Name = "Test Store" };
                context.Stores.Add(store);
                await context.SaveChangesAsync();

                storeId = store.Id;
            }

            using var client = factory.CreateClient();

            var dto = new CreateMachineDto
            {
                Model = "TEST MACHINE",
                Type = MachineType.Machine,
                State = MachineState.Ready,
                StoreId = storeId,
                IsExternal = false
            };

            // Act
            var response = await client.PostAsJsonAsync("/api/Machines", dto);

            // Assert
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var result = await response.Content.ReadFromJsonAsync<MachineDto>();

            Assert.NotNull(result);
            Assert.True(result.Id > 0);
            Assert.Equal("TEST MACHINE", result.Model);
            Assert.Equal(storeId, result.StoreId);
        }

        [Fact]
        public async Task CreateMachine_ReturnsBadRequest_WhenModelIsEmpty()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            using var client = factory.CreateClient();

            var dto = new CreateMachineDto
            {
                Model = "",
                Type = MachineType.Machine,
                State = MachineState.Ready,
                StoreId = 1,
                IsExternal = false
            };

            // Act
            var response = await client.PostAsJsonAsync("/api/Machines", dto);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task UpdateMachine_ReturnsNoContent_WhenMachineExists()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            int machineId;

            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<MokaDbContext>();

                var store = new Store { Name = "Test Store" };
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

                machineId = machine.Id;
            }

            using var client = factory.CreateClient();

            var dto = new UpdateMachineDto
            {
                Model = "UPDATED MODEL",
                Type = MachineType.Machine,
                State = MachineState.Ready,
                IsExternal = false
            };

            // Act
            var response = await client.PutAsJsonAsync(
                $"/api/Machines/{machineId}", dto);

            // Assert
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            await using var verificationScope =
                factory.Services.CreateAsyncScope();

            var verificationContext = verificationScope.ServiceProvider
                .GetRequiredService<MokaDbContext>();

            var updatedMachine = await verificationContext.Machines
                .FindAsync(machineId);

            Assert.NotNull(updatedMachine);
            Assert.Equal("UPDATED MODEL", updatedMachine.Model);
        }

        [Fact]
        public async Task UpdateMachine_ReturnsNotFound_WhenMachineDoesNotExist()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            using var client = factory.CreateClient();

            var dto = new UpdateMachineDto
            {
                Model = "UPDATED MODEL",
                Type = MachineType.Machine,
                State = MachineState.Ready,
                IsExternal = false
            };

            // Act
            var response = await client.PutAsJsonAsync(
                "/api/Machines/999", dto);

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task DeleteMachine_ReturnsNoContent_WhenMachineExists()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            int machineId;

            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<MokaDbContext>();

                var store = new Store { Name = "Test Store" };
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

                machineId = machine.Id;
            }

            using var client = factory.CreateClient();

            // Act
            var response = await client.DeleteAsync(
                $"/api/Machines/{machineId}");

            // Assert
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            await using var verificationScope =
                factory.Services.CreateAsyncScope();

            var verificationContext = verificationScope.ServiceProvider
                .GetRequiredService<MokaDbContext>();

            var deletedMachine = await verificationContext.Machines
                .FindAsync(machineId);

            Assert.Null(deletedMachine);
        }

        [Fact]
        public async Task DeleteMachine_ReturnsNotFound_WhenMachineDoesNotExist()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            using var client = factory.CreateClient();

            // Act
            var response = await client.DeleteAsync("/api/Machines/999");

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task GetMachineTransactions_ReturnsOk_WhenMachineExists()
        {
            // Arrange
            await using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            int machineId;

            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<MokaDbContext>();

                var store = new Store { Name = "Test Store" };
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

                machineId = machine.Id;
            }

            using var client = factory.CreateClient();

            // Act
            var response = await client.GetAsync(
                $"/api/Machines/{machineId}/transactions");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }


    }
}
