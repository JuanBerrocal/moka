using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using System.ComponentModel.DataAnnotations;
using Moka.DTOs;
using Moka.Models;
using Moka.Models.Enums;
using Moka.Tests.Infrastructure;
using Xunit;

using MachineServiceClass = Moka.Services.MachineService;

namespace moka.Tests.Services.MachineService
{
    public class GetMachinesTests
    {
        [Fact]
        public async Task GetMachinesAsync_ReturnsAllMachines()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "SEVILLE WAREHOUSE" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            context.Machines.AddRange(
                new Machine { Model = "MACHINE A", StoreId = store.Id },
                new Machine { Model = "MACHINE B", StoreId = store.Id },
                new Machine { Model = "MACHINE C", StoreId = store.Id }
            );

            await context.SaveChangesAsync();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var result = await service.GetMachinesAsync(new MachineQueryDto());

            Assert.Equal(3, result.TotalItems);
            Assert.Equal(3, result.Items.Count);
        }

        [Fact]
        public async Task GetMachinesAsync_EmptyDatabase_ReturnsEmptyList()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var result = await service.GetMachinesAsync(new MachineQueryDto());

            Assert.Equal(0, result.TotalItems);
            Assert.Empty(result.Items);
        }

        [Fact]
        public async Task GetMachinesAsync_FilterByModel_ReturnsMatchingMachines()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "SEVILLE WAREHOUSE" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            context.Machines.AddRange(
                new Machine { Model = "LA MARZOCCO LINEA", StoreId = store.Id },
                new Machine { Model = "LA MARZOCCO STRADA", StoreId = store.Id },
                new Machine { Model = "NUOVA SIMONELLI APPIA", StoreId = store.Id }
            );

            await context.SaveChangesAsync();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var filters = new MachineQueryDto
            {
                Model = "MARZOCCO"
            };

            var result = await service.GetMachinesAsync(filters);

            Assert.Equal(2, result.TotalItems);
            Assert.All(result.Items, m =>
                Assert.Contains("MARZOCCO", m.Model));
        }

        [Fact]
        public async Task GetMachinesAsync_FilterBySerial_ReturnsMatchingMachines()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "SEVILLE WAREHOUSE" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            context.Machines.AddRange(
                new Machine { Model = "MACHINE A", Serial = "ABC12345", StoreId = store.Id },
                new Machine { Model = "MACHINE B", Serial = "ABC67890", StoreId = store.Id },
                new Machine { Model = "MACHINE C", Serial = "XYZ12345", StoreId = store.Id }
            );

            await context.SaveChangesAsync();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var filters = new MachineQueryDto
            {
                Serial = "ABC"
            };

            var result = await service.GetMachinesAsync(filters);

            Assert.Equal(2, result.TotalItems);
            Assert.All(result.Items, m =>
                Assert.StartsWith("ABC", m.Serial));
        }

        [Fact]
        public async Task GetMachinesAsync_FilterBySapCode_ReturnsMatchingMachines()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "SEVILLE WAREHOUSE" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            context.Machines.AddRange(
                new Machine { Model = "MACHINE A", SapCode = "SAP001", StoreId = store.Id },
                new Machine { Model = "MACHINE B", SapCode = "SAP002", StoreId = store.Id },
                new Machine { Model = "MACHINE C", SapCode = "ABC001", StoreId = store.Id }
            );

            await context.SaveChangesAsync();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var filters = new MachineQueryDto
            {
                SapCode = "SAP"
            };

            var result = await service.GetMachinesAsync(filters);

            Assert.Equal(2, result.TotalItems);
            Assert.All(result.Items, m =>
                Assert.StartsWith("SAP", m.SapCode));
        }

        [Fact]
        public async Task GetMachinesAsync_FilterByType_ReturnsMatchingMachines()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            context.Machines.AddRange(
                new Machine { Model = "Machine 1", Type = MachineType.Machine, StoreId = store.Id },
                new Machine { Model = "Grinder 1", Type = MachineType.Grinder, StoreId = store.Id },
                new Machine { Model = "Grinder 2", Type = MachineType.Grinder, StoreId = store.Id }
            );
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var result = await service.GetMachinesAsync(
                new MachineQueryDto { Type = MachineType.Grinder });

            Assert.Equal(2, result.TotalItems);
            Assert.All(result.Items, m => Assert.Equal(MachineType.Grinder, m.Type));
        }

        [Fact]
        public async Task GetMachinesAsync_FilterByState_ReturnsMatchingMachines()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            context.Machines.AddRange(
                new Machine { Model = "Machine 1", State = MachineState.Ready, StoreId = store.Id },
                new Machine { Model = "Machine 2", State = MachineState.NeedsReview, StoreId = store.Id },
                new Machine { Model = "Machine 3", State = MachineState.Ready, StoreId = store.Id }
            );
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var result = await service.GetMachinesAsync(
                new MachineQueryDto { State = MachineState.Ready });

            Assert.Equal(2, result.TotalItems);
            Assert.All(result.Items, m => Assert.Equal(MachineState.Ready, m.State));
        }

        [Fact]
        public async Task GetMachinesAsync_FilterByStoreId_ReturnsMachinesFromThatStore()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store1 = new Store { Name = "Store 1" };
            var store2 = new Store { Name = "Store 2" };

            context.Stores.AddRange(store1, store2);
            await context.SaveChangesAsync();

            context.Machines.AddRange(
                new Machine { Model = "Machine 1", StoreId = store1.Id },
                new Machine { Model = "Machine 2", StoreId = store1.Id },
                new Machine { Model = "Machine 3", StoreId = store2.Id }
            );
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var result = await service.GetMachinesAsync(
                new MachineQueryDto { StoreId = store2.Id });

            Assert.Single(result.Items);
            Assert.Equal("Machine 3", result.Items[0].Model);
            Assert.Equal(store2.Id, result.Items[0].StoreId);
        }

        [Fact]
        public async Task GetMachinesAsync_FilterByIsExternal_ReturnsMatchingMachines()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            context.Machines.AddRange(
                new Machine { Model = "Machine 1", IsExternal = true, StoreId = store.Id },
                new Machine { Model = "Machine 2", IsExternal = false, StoreId = store.Id },
                new Machine { Model = "Machine 3", IsExternal = true, StoreId = store.Id }
            );
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var result = await service.GetMachinesAsync(
                new MachineQueryDto { IsExternal = true });

            Assert.Equal(2, result.TotalItems);
            Assert.All(result.Items, m => Assert.True(m.IsExternal));
        }

        [Fact]
        public async Task GetMachinesAsync_FilterByPurchaseDateRange_ReturnsMatchingMachines()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            context.Machines.AddRange(
                new Machine
                {
                    Model = "Machine 1",
                    PurchaseDate = new DateOnly(2024, 1, 15),
                    StoreId = store.Id
                },
                new Machine
                {
                    Model = "Machine 2",
                    PurchaseDate = new DateOnly(2024, 6, 10),
                    StoreId = store.Id
                },
                new Machine
                {
                    Model = "Machine 3",
                    PurchaseDate = new DateOnly(2025, 2, 20),
                    StoreId = store.Id
                },
                new Machine
                {
                    Model = "Machine 4",
                    PurchaseDate = null,
                    StoreId = store.Id
                }
            );
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(
                context,
                NullLogger<MachineServiceClass>.Instance);

            var result = await service.GetMachinesAsync(
                new MachineQueryDto
                {
                    PurchaseDateFrom = new DateOnly(2024, 1, 1),
                    PurchaseDateTo = new DateOnly(2024, 12, 31)
                });

            Assert.Equal(2, result.TotalItems);
            Assert.All(result.Items, m =>
            {
                Assert.NotNull(m.PurchaseDate);
                Assert.InRange(
                    m.PurchaseDate.Value,
                    new DateOnly(2024, 1, 1),
                    new DateOnly(2024, 12, 31));
            });
        }

        [Fact]
        public async Task GetMachinesAsync_SortByModelAscending_ReturnsSortedMachines()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            context.Machines.AddRange(
                new Machine { Model = "ZETA", StoreId = store.Id },
                new Machine { Model = "ALPHA", StoreId = store.Id },
                new Machine { Model = "BETA", StoreId = store.Id }
            );
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(context, NullLogger<MachineServiceClass>.Instance);

            var result = await service.GetMachinesAsync(
                new MachineQueryDto { SortBy = "model" });

            Assert.Equal(
                new[] { "ALPHA", "BETA", "ZETA" },
                result.Items.Select(m => m.Model).ToArray());
        }

        [Fact]
        public async Task GetMachinesAsync_SortBySerialDescending_ReturnsSortedMachines()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            context.Machines.AddRange(
                new Machine { Model = "Machine 1", Serial = "SER001", StoreId = store.Id },
                new Machine { Model = "Machine 2", Serial = "SER003", StoreId = store.Id },
                new Machine { Model = "Machine 3", Serial = "SER002", StoreId = store.Id }
            );
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(context, NullLogger<MachineServiceClass>.Instance);

            var result = await service.GetMachinesAsync(
                new MachineQueryDto
                {
                    SortBy = "serial",
                    SortDescending = true
                });

            Assert.Equal(
                new[] { "SER003", "SER002", "SER001" },
                result.Items.Select(m => m.Serial).ToArray());
        }

        [Fact]
        public async Task GetMachinesAsync_SortBySapCodeAscending_ReturnsSortedMachines()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            context.Machines.AddRange(
                new Machine { Model = "Machine 1", SapCode = "SAP003", StoreId = store.Id },
                new Machine { Model = "Machine 2", SapCode = "SAP001", StoreId = store.Id },
                new Machine { Model = "Machine 3", SapCode = "SAP002", StoreId = store.Id }
            );
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(context, NullLogger<MachineServiceClass>.Instance);

            var result = await service.GetMachinesAsync(
                new MachineQueryDto { SortBy = "sapcode" });

            Assert.Equal(
                new[] { "SAP001", "SAP002", "SAP003" },
                result.Items.Select(m => m.SapCode).ToArray());
        }

        [Fact]
        public async Task GetMachinesAsync_SortByPurchaseDateDescending_ReturnsSortedMachines()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            context.Machines.AddRange(
                new Machine { Model = "Machine 1", PurchaseDate = new DateOnly(2023, 5, 1), StoreId = store.Id },
                new Machine { Model = "Machine 2", PurchaseDate = new DateOnly(2025, 1, 1), StoreId = store.Id },
                new Machine { Model = "Machine 3", PurchaseDate = new DateOnly(2024, 3, 1), StoreId = store.Id }
            );
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(context, NullLogger<MachineServiceClass>.Instance);

            var result = await service.GetMachinesAsync(
                new MachineQueryDto
                {
                    SortBy = "purchasedate",
                    SortDescending = true
                });

            Assert.Equal(
                new[]
                {
            new DateOnly(2025, 1, 1),
            new DateOnly(2024, 3, 1),
            new DateOnly(2023, 5, 1)
                },
                result.Items.Select(m => m.PurchaseDate!.Value).ToArray());
        }

        [Fact]
        public async Task GetMachinesAsync_SortByStateAscending_ReturnsSortedMachines()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            context.Machines.AddRange(
                new Machine { Model = "Machine 1", State = MachineState.Ready, StoreId = store.Id },
                new Machine { Model = "Machine 2", State = MachineState.Unknown, StoreId = store.Id },
                new Machine { Model = "Machine 3", State = MachineState.NeedsReview, StoreId = store.Id }
            );
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(context, NullLogger<MachineServiceClass>.Instance);

            var result = await service.GetMachinesAsync(
                new MachineQueryDto { SortBy = "state" });

            Assert.Equal(
                new[]
                {
            MachineState.Unknown,
            MachineState.Ready,
            MachineState.NeedsReview
                },
                result.Items.Select(m => m.State).ToArray());
        }

        [Fact]
        public async Task GetMachinesAsync_SortByAssetAscending_ReturnsSortedMachines()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            context.Machines.AddRange(
                new Machine { Model = "Machine 1", Asset = "ASSET003", StoreId = store.Id },
                new Machine { Model = "Machine 2", Asset = "ASSET001", StoreId = store.Id },
                new Machine { Model = "Machine 3", Asset = "ASSET002", StoreId = store.Id }
            );
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(context, NullLogger<MachineServiceClass>.Instance);

            var result = await service.GetMachinesAsync(
                new MachineQueryDto { SortBy = "asset" });

            Assert.Equal(
                new[] { "ASSET001", "ASSET002", "ASSET003" },
                result.Items.Select(m => m.Asset).ToArray());
        }

        [Fact]
        public async Task GetMachinesAsync_SortByStoreIdDescending_ReturnsSortedMachines()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store1 = new Store { Name = "Store 1" };
            var store2 = new Store { Name = "Store 2" };
            var store3 = new Store { Name = "Store 3" };

            context.Stores.AddRange(store1, store2, store3);
            await context.SaveChangesAsync();

            context.Machines.AddRange(
                new Machine { Model = "Machine 1", StoreId = store1.Id },
                new Machine { Model = "Machine 2", StoreId = store3.Id },
                new Machine { Model = "Machine 3", StoreId = store2.Id }
            );
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(context, NullLogger<MachineServiceClass>.Instance);

            var result = await service.GetMachinesAsync(
                new MachineQueryDto
                {
                    SortBy = "storeid",
                    SortDescending = true
                });

            Assert.Equal(
                new[] { store3.Id, store2.Id, store1.Id },
                result.Items.Select(m => m.StoreId).ToArray());
        }

        [Fact]
        public async Task GetMachinesAsync_Pagination_ReturnsCorrectPage()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            for (int i = 1; i <= 5; i++)
            {
                context.Machines.Add(new Machine
                {
                    Model = $"Machine {i}",
                    StoreId = store.Id
                });
            }

            await context.SaveChangesAsync();

            var service = new MachineServiceClass(context, NullLogger<MachineServiceClass>.Instance);

            var result = await service.GetMachinesAsync(
                new MachineQueryDto
                {
                    Page = 2,
                    PageSize = 2
                });

            Assert.Equal(5, result.TotalItems);
            Assert.Equal(2, result.Page);
            Assert.Equal(2, result.PageSize);
            Assert.Equal(2, result.Items.Count);
            Assert.Equal(
                new[] { "Machine 3", "Machine 4" },
                result.Items.Select(m => m.Model).ToArray());
        }

        [Fact]
        public async Task GetMachinesAsync_PaginationLastPage_ReturnsRemainingItems()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            for (int i = 1; i <= 5; i++)
            {
                context.Machines.Add(new Machine
                {
                    Model = $"Machine {i}",
                    StoreId = store.Id
                });
            }

            await context.SaveChangesAsync();

            var service = new MachineServiceClass(context, NullLogger<MachineServiceClass>.Instance);

            var result = await service.GetMachinesAsync(
                new MachineQueryDto
                {
                    Page = 3,
                    PageSize = 2
                });

            Assert.Equal(5, result.TotalItems);
            Assert.Equal(3, result.Page);
            Assert.Single(result.Items);
            Assert.Equal("Machine 5", result.Items[0].Model);
        }

        [Fact]
        public async Task GetMachinesAsync_PageBeyondAvailablePages_ReturnsEmptyList()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            context.Machines.Add(new Machine
            {
                Model = "Machine 1",
                StoreId = store.Id
            });
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(context, NullLogger<MachineServiceClass>.Instance);

            var result = await service.GetMachinesAsync(
                new MachineQueryDto
                {
                    Page = 5,
                    PageSize = 2
                });

            Assert.Equal(1, result.TotalItems);
            Assert.Equal(5, result.Page);
            Assert.Empty(result.Items);
        }

        [Fact]
        public async Task GetMachinesAsync_InvalidPage_ThrowsValidationException()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new MachineServiceClass(context, NullLogger<MachineServiceClass>.Instance);

            await Assert.ThrowsAsync<ValidationException>(() =>
                service.GetMachinesAsync(new MachineQueryDto { Page = 0 }));
        }

        [Fact]
        public async Task GetMachinesAsync_InvalidPageSize_ThrowsValidationException()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new MachineServiceClass(context, NullLogger<MachineServiceClass>.Instance);

            await Assert.ThrowsAsync<ValidationException>(() =>
                service.GetMachinesAsync(new MachineQueryDto { PageSize = 101 }));
        }

        [Fact]
        public async Task GetMachinesAsync_InvalidType_ThrowsValidationException()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new MachineServiceClass(context, NullLogger<MachineServiceClass>.Instance);

            await Assert.ThrowsAsync<ValidationException>(() =>
                service.GetMachinesAsync(
                    new MachineQueryDto { Type = (MachineType)999 }));
        }

        [Fact]
        public async Task GetMachinesAsync_InvalidPurchaseDateRange_ThrowsValidationException()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new MachineServiceClass(context, NullLogger<MachineServiceClass>.Instance);

            await Assert.ThrowsAsync<ValidationException>(() =>
                service.GetMachinesAsync(
                    new MachineQueryDto
                    {
                        PurchaseDateFrom = new DateOnly(2025, 1, 1),
                        PurchaseDateTo = new DateOnly(2024, 1, 1)
                    }));
        }

        [Fact]
        public async Task GetMachinesAsync_DefaultSorting_ReturnsMachinesByIdAscending()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Main Store" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            context.Machines.AddRange(
                new Machine { Model = "Machine C", StoreId = store.Id },
                new Machine { Model = "Machine A", StoreId = store.Id },
                new Machine { Model = "Machine B", StoreId = store.Id }
            );
            await context.SaveChangesAsync();

            var service = new MachineServiceClass(context, NullLogger<MachineServiceClass>.Instance);

            var result = await service.GetMachinesAsync(new MachineQueryDto());

            Assert.Equal(
                result.Items.OrderBy(m => m.Id).Select(m => m.Id),
                result.Items.Select(m => m.Id));
        }
    }
}
