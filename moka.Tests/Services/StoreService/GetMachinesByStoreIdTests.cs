using Microsoft.Extensions.Logging.Abstractions;
using Moka.DTOs;
using Moka.Exceptions;
using Moka.Models;
using Moka.Tests.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using StoreServiceClass = Moka.Services.StoreService;


namespace moka.Tests.Services.StoreService
{
    public class GetMachinesByStoreIdTests
    {

        [Fact]
        public async Task GetMachinesByStoreIdAsync_ExistingStore_ReturnsMachines()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "SEVILLE WAREHOUSE" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var machines = new List<Machine>
    {
        new() { Model = "MACHINE A", StoreId = store.Id },
        new() { Model = "MACHINE B", StoreId = store.Id }
    };

            context.Machines.AddRange(machines);
            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            var result = await service.GetMachinesByStoreIdAsync(store.Id);

            Assert.NotNull(result);
            Assert.Equal(2, result.Count);
            Assert.Contains(result, m => m.Id == machines[0].Id);
            Assert.Contains(result, m => m.Id == machines[1].Id);
        }

        [Fact]
        public async Task GetMachinesByStoreIdAsync_NonExistentStore_ThrowsNotFoundException()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            await Assert.ThrowsAsync<NotFoundException>(
                () => service.GetMachinesByStoreIdAsync(999));
        }

        [Fact]
        public async Task GetMachinesByStoreIdAsync_StoreWithoutMachines_ReturnsEmptyList()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "EMPTY WAREHOUSE" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            var result = await service.GetMachinesByStoreIdAsync(store.Id);

            Assert.NotNull(result);
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetMachinesByStoreIdAsync_ReturnsOnlyMachinesBelongingToStore()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store1 = new Store { Name = "SEVILLE WAREHOUSE" };
            var store2 = new Store { Name = "MADRID WAREHOUSE" };

            context.Stores.AddRange(store1, store2);
            await context.SaveChangesAsync();

            var machine1 = new Machine
            {
                Model = "MACHINE A",
                StoreId = store1.Id
            };

            var machine2 = new Machine
            {
                Model = "MACHINE B",
                StoreId = store1.Id
            };

            var machine3 = new Machine
            {
                Model = "MACHINE C",
                StoreId = store2.Id
            };

            context.Machines.AddRange(machine1, machine2, machine3);
            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            var result = await service.GetMachinesByStoreIdAsync(store1.Id);

            Assert.Equal(2, result.Count);
            Assert.All(result, machine => Assert.Equal(store1.Id, machine.StoreId));

            Assert.DoesNotContain(result, machine => machine.Id == machine3.Id);
        }

        [Fact]
        public async Task GetMachinesByStoreIdAsync_ReturnsMachinesInIdOrder()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "SEVILLE WAREHOUSE" };
            context.Stores.Add(store);
            await context.SaveChangesAsync();

            context.Machines.AddRange(
                new Machine { Model = "MACHINE C", StoreId = store.Id },
                new Machine { Model = "MACHINE A", StoreId = store.Id },
                new Machine { Model = "MACHINE B", StoreId = store.Id }
            );

            await context.SaveChangesAsync();

            var service = new StoreServiceClass(
                context,
                NullLogger<StoreServiceClass>.Instance);

            var result = await service.GetMachinesByStoreIdAsync(store.Id);

            var ids = result.Select(m => m.Id).ToList();

            Assert.Equal(ids.OrderBy(id => id).ToList(), ids);
        }
    }
}
