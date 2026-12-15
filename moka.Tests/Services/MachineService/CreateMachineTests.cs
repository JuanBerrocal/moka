using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Abstractions;
using Moka.DTOs;
using Moka.DTOs;
using Moka.Models;
using Moka.Models;
using Moka.Models.Enums;
using Moka.Models.Enums;
using Moka.Tests.Infrastructure;
using Moka.Tests.Infrastructure;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;
using MachineServiceClass = Moka.Services.MachineService;

namespace Moka.Tests.Services.MachineService
{
        public class CreateMachineTests
        {
            [Fact]
            public async Task CreateMachineAsync_ValidMachine_CreatesAndReturnsMachine()
            {
                await using var database = await TestDatabase.CreateAsync();
                await using var context = database.CreateContext();

                var store = new Store { Name = "Main Store" };
                context.Stores.Add(store);
                await context.SaveChangesAsync();

                var service = new MachineServiceClass(
                    context,
                    NullLogger<MachineServiceClass>.Instance);

                var dto = new CreateMachineDto
                {
                    Model = "La Marzocco Linea",
                    Serial = "ABC123",
                    Type = MachineType.Machine,
                    State = MachineState.Ready,
                    StoreId = store.Id,
                    IsExternal = false
                };

                var result = await service.CreateMachineAsync(dto);

                Assert.True(result.Id > 0);
                Assert.Equal("LA MARZOCCO LINEA", result.Model);
                Assert.Equal("ABC123", result.Serial);
                Assert.Equal(MachineType.Machine, result.Type);
                Assert.Equal(MachineState.Ready, result.State);
                Assert.Equal(store.Id, result.StoreId);

                var savedMachine = await context.Machines.FindAsync(result.Id);

                Assert.NotNull(savedMachine);
                Assert.Equal(result.Id, savedMachine.Id);
            }

            [Fact]
            public async Task CreateMachineAsync_NullDto_ThrowsValidationException()
            {
                await using var database = await TestDatabase.CreateAsync();
                await using var context = database.CreateContext();

                var service = new MachineServiceClass(
                    context,
                    NullLogger<MachineServiceClass>.Instance);

                await Assert.ThrowsAsync<ValidationException>(() =>
                    service.CreateMachineAsync(null!));
            }

            [Fact]
            public async Task CreateMachineAsync_EmptyModel_ThrowsValidationException()
            {
                await using var database = await TestDatabase.CreateAsync();
                await using var context = database.CreateContext();

                var store = new Store { Name = "Main Store" };
                context.Stores.Add(store);
                await context.SaveChangesAsync();

                var service = new MachineServiceClass(
                    context,
                    NullLogger<MachineServiceClass>.Instance);

                var dto = new CreateMachineDto
                {
                    Model = " ",
                    StoreId = store.Id
                };

                await Assert.ThrowsAsync<ValidationException>(() =>
                    service.CreateMachineAsync(dto));
            }

            [Theory]
            [InlineData(0)]
            [InlineData(-1)]
            public async Task CreateMachineAsync_InvalidStoreId_ThrowsValidationException(int storeId)
            {
                await using var database = await TestDatabase.CreateAsync();
                await using var context = database.CreateContext();

                var service = new MachineServiceClass(
                    context,
                    NullLogger<MachineServiceClass>.Instance);

                var dto = new CreateMachineDto
                {
                    Model = "LA MARZOCCO LINEA",
                    StoreId = storeId
                };

                await Assert.ThrowsAsync<ValidationException>(() =>
                    service.CreateMachineAsync(dto));
            }

            [Fact]
            public async Task CreateMachineAsync_NonexistentStore_ThrowsValidationException()
            {
                await using var database = await TestDatabase.CreateAsync();
                await using var context = database.CreateContext();

                var service = new MachineServiceClass(
                    context,
                    NullLogger<MachineServiceClass>.Instance);

                var dto = new CreateMachineDto
                {
                    Model = "LA MARZOCCO LINEA",
                    StoreId = 999
                };

                await Assert.ThrowsAsync<ValidationException>(() =>
                    service.CreateMachineAsync(dto));
            }

        [Fact]
        public async Task CreateMachineAsync_NormalizesTextFields()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var dto = new CreateMachineDto
            {
                Model = "  la marzocco linea  ",
                Serial = "  abc123  ",
                SapCode = "  sap001  ",
                Asset = "  asset01  ",
                Assignment = "  client a  ",
                Notes = "  Machine notes  ",
                StoreId = store.Id
            };

            var result = await service.CreateMachineAsync(dto);

            Assert.Equal("LA MARZOCCO LINEA", result.Model);
            Assert.Equal("ABC123", result.Serial);
            Assert.Equal("SAP001", result.SapCode);
            Assert.Equal("ASSET01", result.Asset);
            Assert.Equal("CLIENT A", result.Assignment);
            Assert.Equal("Machine notes", result.Notes);
        }

        [Fact]
        public async Task CreateMachineAsync_WhitespaceOptionalFields_SetsFieldsToNull()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var dto = new CreateMachineDto
            {
                Model = "Machine A",
                Serial = " ",
                SapCode = " ",
                Asset = " ",
                Assignment = " ",
                Notes = "   ",
                StoreId = store.Id
            };

            var result = await service.CreateMachineAsync(dto);

            Assert.Null(result.Serial);
            Assert.Null(result.SapCode);
            Assert.Null(result.Asset);
            Assert.Null(result.Assignment);
            Assert.Equal(string.Empty, result.Notes);
        }

        [Fact]
        public async Task CreateMachineAsync_NullOptionalFields_PreservesNull()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var dto = new CreateMachineDto
            {
                Model = "Machine A",
                StoreId = store.Id
            };

            var result = await service.CreateMachineAsync(dto);

            Assert.Null(result.Serial);
            Assert.Null(result.SapCode);
            Assert.Null(result.Asset);
            Assert.Null(result.Assignment);
            Assert.Null(result.Notes);
        }

        [Fact]
        public async Task CreateMachineAsync_WithPurchaseDate_SavesPurchaseDate()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var purchaseDate = new DateOnly(2024, 5, 15);

            var dto = new CreateMachineDto
            {
                Model = "Machine A",
                StoreId = store.Id,
                PurchaseDate = purchaseDate
            };

            var result = await service.CreateMachineAsync(dto);

            Assert.Equal(purchaseDate, result.PurchaseDate);
        }

        [Fact]
        public async Task CreateMachineAsync_ExternalMachine_SavesIsExternal()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var dto = new CreateMachineDto
            {
                Model = "External Machine",
                StoreId = store.Id,
                IsExternal = true
            };

            var result = await service.CreateMachineAsync(dto);

            Assert.True(result.IsExternal);
        }

        [Fact]
        public async Task CreateMachineAsync_InvalidMachineType_ThrowsValidationException()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var dto = new CreateMachineDto
            {
                Model = "Machine A",
                StoreId = store.Id,
                Type = (MachineType)999
            };

            await Assert.ThrowsAsync<ValidationException>(() =>
                service.CreateMachineAsync(dto));
        }

        [Fact]
        public async Task CreateMachineAsync_InvalidMachineState_ThrowsValidationException()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var dto = new CreateMachineDto
            {
                Model = "Machine A",
                StoreId = store.Id,
                State = (MachineState)999
            };

            await Assert.ThrowsAsync<ValidationException>(() =>
                service.CreateMachineAsync(dto));
        }

        [Fact]
        public async Task CreateMachineAsync_UnknownMachineType_IsAccepted()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var dto = new CreateMachineDto
            {
                Model = "Machine A",
                StoreId = store.Id,
                Type = MachineType.Unknown
            };

            var result = await service.CreateMachineAsync(dto);

            Assert.Equal(MachineType.Unknown, result.Type);
        }

        [Fact]
        public async Task CreateMachineAsync_UnknownMachineState_IsAccepted()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var dto = new CreateMachineDto
            {
                Model = "Machine A",
                StoreId = store.Id,
                State = MachineState.Unknown
            };

            var result = await service.CreateMachineAsync(dto);

            Assert.Equal(MachineState.Unknown, result.State);
        }

        [Fact]
        public async Task CreateMachineAsync_CreatedMachine_IsPersistedCorrectly()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var dto = new CreateMachineDto
            {
                Model = "  la marzocco linea  ",
                Serial = "  abc123  ",
                SapCode = " sap001 ",
                Asset = " asset01 ",
                Type = MachineType.Machine,
                State = MachineState.Ready,
                StoreId = store.Id,
                Assignment = " client a ",
                IsExternal = true,
                Notes = " Some notes "
            };

            var result = await service.CreateMachineAsync(dto);

            var savedMachine = await context.Machines
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == result.Id);

            Assert.NotNull(savedMachine);
            Assert.Equal("LA MARZOCCO LINEA", savedMachine.Model);
            Assert.Equal("ABC123", savedMachine.Serial);
            Assert.Equal("SAP001", savedMachine.SapCode);
            Assert.Equal("ASSET01", savedMachine.Asset);
            Assert.Equal(MachineType.Machine, savedMachine.Type);
            Assert.Equal(MachineState.Ready, savedMachine.State);
            Assert.Equal(store.Id, savedMachine.StoreId);
            Assert.Equal("CLIENT A", savedMachine.Assignment);
            Assert.True(savedMachine.IsExternal);
            Assert.Equal("Some notes", savedMachine.Notes);
        }
    }
    }

