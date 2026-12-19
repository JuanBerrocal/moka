using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moka.DTOs;
using Moka.Exceptions;
using Moka.Models;
using Moka.Models.Enums;
using Moka.Tests.Infrastructure;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TransactionServiceClass = Moka.Services.TransactionService;

namespace moka.Tests.Services.TransactionService
{
    public class CreateTransactionTests
    {
        [Fact]
        public async Task CreateTransactionAsync_ValidTransaction_UpdatesMachineStore()
        {
            // ARRANGE: Create a temporary database.
            await using var database = await TestDatabase.CreateAsync();

            await using var context = database.CreateContext();

            // Create the origin and destination stores.
            var origin = new Store
            {
                Name = "Origin Store"
            };

            var destination = new Store
            {
                Name = "Destination Store"
            };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            // Create a machine initially located in the origin store.
            var machine = new Machine
            {
                Model = "Test Coffee Machine",
                StoreId = origin.Id
            };

            context.Machines.Add(machine);
            await context.SaveChangesAsync();

            // Instantiate the service.
            var logger = NullLogger<TransactionServiceClass>.Instance;

            var service = new TransactionServiceClass(context, logger);

            // ACT: Create a transaction.
            var movementType = Enum.GetValues<MovementType>()
                .First(value => value != MovementType.Unknown);

            var dto = new CreateTransactionDto
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = movementType,
                Temporary = false,
                TransactionLines = new List<CreateTransactionLineDto>
                {
                    new CreateTransactionLineDto
                    {
                        MachineId = machine.Id
                    }
                }
            };

            var result = await service.CreateTransactionAsync(dto);

            // ASSERT: Verify the transaction was created.
            Assert.True(result.TransactionId > 0);
            Assert.Empty(result.Warnings);

            // Verify that the machine now belongs to the destination store.
            await using var verificationContext = database.CreateContext();

            var updatedMachine = await verificationContext.Machines
                .AsNoTracking()
                .FirstAsync(m => m.Id == machine.Id);




            Assert.Equal(destination.Id, updatedMachine.StoreId);

            // Verify that the transaction was saved.
            var savedTransaction = await verificationContext.Transactions
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == result.TransactionId);

            Assert.NotNull(savedTransaction);
            Assert.Equal(origin.Id, savedTransaction.OriginId);
            Assert.Equal(destination.Id, savedTransaction.DestinationId);
        }


        [Fact]
        public async Task CreateTransactionAsync_MachineStoreDiffersFromOrigin_CreatesTransactionWithWarning()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var recordedStore = new Store { Name = "Recorded Store" };
            var origin = new Store { Name = "Declared Origin" };
            var destination = new Store { Name = "Destination" };

            context.Stores.AddRange(recordedStore, origin, destination);
            await context.SaveChangesAsync();

            var machine = new Machine
            {
                Model = "Test Coffee Machine",
                StoreId = recordedStore.Id
            };

            context.Machines.Add(machine);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var movementType = Enum.GetValues<MovementType>()
                .First(value => value != MovementType.Unknown);

            var dto = new CreateTransactionDto
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = movementType,
                Temporary = false,
                TransactionLines = new List<CreateTransactionLineDto>
        {
            new CreateTransactionLineDto
            {
                MachineId = machine.Id
            }
        }
            };

            // ACT
            var result = await service.CreateTransactionAsync(dto);

            // ASSERT
            Assert.True(result.TransactionId > 0);
            Assert.Single(result.Warnings);

            Assert.Contains(
                machine.Id.ToString(),
                result.Warnings[0].Message);

            Assert.Contains(
                recordedStore.Id.ToString(),
                result.Warnings[0].Message);

            Assert.Contains(
                origin.Id.ToString(),
                result.Warnings[0].Message);

            await using var verificationContext = database.CreateContext();

            var updatedMachine = await verificationContext.Machines
                .AsNoTracking()
                .FirstAsync(m => m.Id == machine.Id);

            Assert.Equal(destination.Id, updatedMachine.StoreId);

            // Checks that the transaction was saved with the declared origin, not the recorded store.
            var savedTransaction = await verificationContext.Transactions
                .AsNoTracking().FirstAsync(t => t.Id == result.TransactionId);

            Assert.Equal(origin.Id, savedTransaction.OriginId);
        }


        [Fact]
        public async Task CreateTransactionAsync_MachineDuplicateIds_ThrowsValidationException()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };


            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machine = new Machine { Model = "Test Coffee Machine", StoreId = origin.Id };
            context.Machines.Add(machine);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var dto = new CreateTransactionDto
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = MovementType.Installation,
                Temporary = false,
                TransactionLines = new List<CreateTransactionLineDto>
                {
                    new CreateTransactionLineDto { MachineId = machine.Id },
                    new CreateTransactionLineDto { MachineId = machine.Id } // Duplicate ID
                }
            };

            // ACT + ASSERT
            var exception = await Assert.ThrowsAsync<ValidationException>(() => service.CreateTransactionAsync(dto));

            Assert.Equal("Each machine can only appear once in a transaction.", exception.Message);

            // Verify that no transaction was saved.
            Assert.Equal(0, await context.Transactions.CountAsync());
        }


        [Fact]
        public async Task CreateTransactionAsync_NonExistentMachineId_ThrowsValidationException()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            // Use an ID that does not exist in the database.
            var nonExistentMachineId = 9999;

            var dto = new CreateTransactionDto
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = MovementType.Installation,
                Temporary = false,
                TransactionLines = new List<CreateTransactionLineDto>
        {
            new CreateTransactionLineDto
            {
                MachineId = nonExistentMachineId
            }
        }
            };

            // ACT + ASSERT
            var exception = await Assert.ThrowsAsync<ValidationException>(
                () => service.CreateTransactionAsync(dto));

            Assert.Equal("One or more machines do not exist.", exception.Message);

            // Verify that no transaction was saved.
            Assert.Equal(0, await context.Transactions.CountAsync());
        }


        [Fact]
        public async Task CreateTransactionAsync_NonExistentStoreId_ThrowsValidationException()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            context.Stores.Add(origin);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            const int nonExistentStoreId = 9999;

            var dto = new CreateTransactionDto
            {
                OriginId = origin.Id,
                DestinationId = nonExistentStoreId,
                Date = new DateOnly(2026, 1, 15),
                MovementType = MovementType.Installation,
                Temporary = false,
                TransactionLines = new List<CreateTransactionLineDto>
        {
            new CreateTransactionLineDto
            {
                MachineId = 9999
            }
        }
            };

            // ACT + ASSERT
            var exception = await Assert.ThrowsAsync<ValidationException>(
                () => service.CreateTransactionAsync(dto));

            Assert.Equal(
                "Origin or destination store does not exist.",
                exception.Message);

            // Verify that no transaction was saved.
            Assert.Equal(0, await context.Transactions.CountAsync());
        }


        [Fact]
        public async Task CreateTransactionAsync_SameOriginAndDestination_ThrowsValidationException()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var store = new Store { Name = "Test Store" };

            context.Stores.Add(store);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var dto = new CreateTransactionDto
            {
                OriginId = store.Id,
                DestinationId = store.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = MovementType.Installation,
                Temporary = false,
                TransactionLines = new List<CreateTransactionLineDto>
        {
            new CreateTransactionLineDto
            {
                MachineId = 9999
            }
        }
            };

            // ACT + ASSERT
            var exception = await Assert.ThrowsAsync<ValidationException>(
                () => service.CreateTransactionAsync(dto));

            Assert.Equal(
                "Origin and destination must be different.",
                exception.Message);

            // Verify that no transaction was saved.
            Assert.Equal(0, await context.Transactions.CountAsync());
        }


        [Fact]
        public async Task CreateTransactionAsync_InvalidDate_ThrowsValidationException()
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
                Model = "Test Coffee Machine",
                StoreId = origin.Id
            };

            context.Machines.Add(machine);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var dto = new CreateTransactionDto
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(1999, 12, 31),
                MovementType = MovementType.Installation,
                Temporary = false,
                TransactionLines = new List<CreateTransactionLineDto>
        {
            new CreateTransactionLineDto
            {
                MachineId = machine.Id
            }
        }
            };

            // ACT + ASSERT
            var exception = await Assert.ThrowsAsync<ValidationException>(
                () => service.CreateTransactionAsync(dto));

            Assert.Equal(
                "Invalid transaction date.",
                exception.Message);

            // Verify that no transaction was saved.
            Assert.Equal(0, await context.Transactions.CountAsync());
        }


        [Fact]
        public async Task CreateTransactionAsync_InvalidMovementType_ThrowsValidationException()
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
                Model = "Test Coffee Machine",
                StoreId = origin.Id
            };

            context.Machines.Add(machine);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var dto = new CreateTransactionDto
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = MovementType.Unknown,
                Temporary = false,
                TransactionLines = new List<CreateTransactionLineDto>
        {
            new CreateTransactionLineDto
            {
                MachineId = machine.Id
            }
        }
            };

            // ACT + ASSERT
            var exception = await Assert.ThrowsAsync<ValidationException>(
                () => service.CreateTransactionAsync(dto));

            Assert.Equal(
                "Invalid movement type.",
                exception.Message);

            // Verify that no transaction was saved.
            Assert.Equal(0, await context.Transactions.CountAsync());
        }


        [Fact]
        public async Task CreateTransactionAsync_EmptyTransactionLines_ThrowsValidationException()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var dto = new CreateTransactionDto
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = MovementType.Installation,
                Temporary = false,
                TransactionLines = new List<CreateTransactionLineDto>()
            };

            // ACT + ASSERT
            var exception = await Assert.ThrowsAsync<ValidationException>(
                () => service.CreateTransactionAsync(dto));

            Assert.Equal(
                "At least one transaction line is required.",
                exception.Message);

            // Verify that no transaction was saved.
            Assert.Equal(0, await context.Transactions.CountAsync());
        }


        [Fact]
        public async Task CreateTransactionAsync_InvalidMachineId_ThrowsValidationException()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var dto = new CreateTransactionDto
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = MovementType.Installation,
                Temporary = false,
                TransactionLines = new List<CreateTransactionLineDto>
        {
            new CreateTransactionLineDto
            {
                MachineId = 0
            }
        }
            };

            // ACT + ASSERT
            var exception = await Assert.ThrowsAsync<ValidationException>(
                () => service.CreateTransactionAsync(dto));

            Assert.Equal(
                "Every transaction line must contain a valid MachineId.",
                exception.Message);

            // Verify that no transaction was saved.
            Assert.Equal(0, await context.Transactions.CountAsync());
        }


        [Fact]
        public async Task CreateTransactionAsync_NegativeMachineId_ThrowsValidationException()
        {
            // ARRANGE
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin Store" };
            var destination = new Store { Name = "Destination Store" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var dto = new CreateTransactionDto
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = MovementType.Installation,
                Temporary = false,
                TransactionLines = new List<CreateTransactionLineDto>
        {
            new CreateTransactionLineDto
            {
                MachineId = -1
            }
        }
            };

            // ACT + ASSERT
            var exception = await Assert.ThrowsAsync<ValidationException>(
                () => service.CreateTransactionAsync(dto));

            Assert.Equal(
                "Every transaction line must contain a valid MachineId.",
                exception.Message);

            // Verify that no transaction was saved.
            Assert.Equal(0, await context.Transactions.CountAsync());
        }


        [Fact]
        public async Task CreateTransactionAsync_TemporaryMovement_UpdatesMachineStore()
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
                Model = "Test Coffee Machine",
                StoreId = origin.Id
            };

            context.Machines.Add(machine);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var dto = new CreateTransactionDto
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = MovementType.Installation,
                Temporary = true,
                TransactionLines = new List<CreateTransactionLineDto>
        {
            new CreateTransactionLineDto
            {
                MachineId = machine.Id
            }
        }
            };

            // ACT
            var result = await service.CreateTransactionAsync(dto);

            // ASSERT
            Assert.True(result.TransactionId > 0);
            Assert.Empty(result.Warnings);

            await using var verificationContext = database.CreateContext();

            var updatedMachine = await verificationContext.Machines
                .AsNoTracking()
                .FirstAsync(m => m.Id == machine.Id);

            Assert.Equal(destination.Id, updatedMachine.StoreId);

            var savedTransaction = await verificationContext.Transactions
                .AsNoTracking()
                .FirstAsync(t => t.Id == result.TransactionId);

            Assert.True(savedTransaction.Temporary);
            Assert.Equal(origin.Id, savedTransaction.OriginId);
            Assert.Equal(destination.Id, savedTransaction.DestinationId);
        }

        [Fact]
        public async Task CreateTransaction_LocationMismatch_ReturnsWarningWithCorrectDetails()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin" };
            var destination = new Store { Name = "Destination" };
            var previousStore = new Store { Name = "Previous" };

            context.Stores.AddRange(origin, destination, previousStore);
            await context.SaveChangesAsync();

            var machine = new Machine
            {
                Model = "MACHINE A",
                StoreId = previousStore.Id
            };

            context.Machines.Add(machine);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var dto = new CreateTransactionDto
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = DateOnly.FromDateTime(DateTime.Today),
                MovementType = MovementType.Transfer,
                TransactionLines = new List<CreateTransactionLineDto>
                {
                    new() { MachineId = machine.Id }
                }
            };

            var result = await service.CreateTransactionAsync(dto);

            Assert.Single(result.Warnings);

            var warning = result.Warnings[0];

            Assert.Equal(machine.Id, warning.MachineId);
            Assert.Equal(previousStore.Id, warning.PreviousStoreId);
            Assert.Equal(origin.Id, warning.ActualOriginId);

            Assert.Contains(previousStore.Id.ToString(), warning.Message);
            Assert.Contains(origin.Id.ToString(), warning.Message);

            // The machine must still be moved to the destination.
            Assert.Equal(destination.Id, machine.StoreId);
        }

        [Fact]
        public async Task CreateTransaction_MatchingLocation_ReturnsNoWarnings()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin" };
            var destination = new Store { Name = "Destination" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machine = new Machine
            {
                Model = "MACHINE A",
                StoreId = origin.Id
            };

            context.Machines.Add(machine);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var dto = new CreateTransactionDto
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = DateOnly.FromDateTime(DateTime.Today),
                MovementType = MovementType.Transfer,
                TransactionLines = new List<CreateTransactionLineDto>
                {
                    new() { MachineId = machine.Id }
                }
            };

            var result = await service.CreateTransactionAsync(dto);

            Assert.Empty(result.Warnings);
            Assert.Equal(destination.Id, machine.StoreId);
        }

        [Fact]
        public async Task CreateTransaction_MultipleLocationMismatches_ReturnsSeparateWarnings()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin" };
            var destination = new Store { Name = "Destination" };
            var previousStore1 = new Store { Name = "Previous 1" };
            var previousStore2 = new Store { Name = "Previous 2" };

            context.Stores.AddRange(
                origin,
                destination,
                previousStore1,
                previousStore2);

            await context.SaveChangesAsync();

            var machine1 = new Machine
            {
                Model = "MACHINE A",
                StoreId = previousStore1.Id
            };

            var machine2 = new Machine
            {
                Model = "MACHINE B",
                StoreId = previousStore2.Id
            };

            context.Machines.AddRange(machine1, machine2);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var dto = new CreateTransactionDto
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = DateOnly.FromDateTime(DateTime.Today),
                MovementType = MovementType.Transfer,
                TransactionLines = new List<CreateTransactionLineDto>
                {
                    new() { MachineId = machine1.Id },
                    new() { MachineId = machine2.Id }
                }
            };

            var result = await service.CreateTransactionAsync(dto);

            Assert.Equal(2, result.Warnings.Count);

            var warning1 = result.Warnings.Single(
                w => w.MachineId == machine1.Id);

            var warning2 = result.Warnings.Single(
                w => w.MachineId == machine2.Id);

            Assert.Equal(previousStore1.Id, warning1.PreviousStoreId);
            Assert.Equal(origin.Id, warning1.ActualOriginId);

            Assert.Equal(previousStore2.Id, warning2.PreviousStoreId);
            Assert.Equal(origin.Id, warning2.ActualOriginId);

            // Both machines must move to the destination.
            Assert.Equal(destination.Id, machine1.StoreId);
            Assert.Equal(destination.Id, machine2.StoreId);
        }

        [Fact]
        public async Task CreateTransaction_NullTransactionLine_ThrowsValidationException()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin" };
            var destination = new Store { Name = "Destination" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var dto = new CreateTransactionDto
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = DateOnly.FromDateTime(DateTime.Today),
                MovementType = MovementType.Transfer,
                TransactionLines = new List<CreateTransactionLineDto>
                {
                    null!
                }
            };

            await Assert.ThrowsAsync<ValidationException>(
                () => service.CreateTransactionAsync(dto));
        }

        [Fact]
        public async Task CreateTransaction_DuplicateMachineIds_ThrowsValidationException()
        {
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store { Name = "Origin" };
            var destination = new Store { Name = "Destination" };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machine = new Machine
            {
                Model = "MACHINE A",
                StoreId = origin.Id
            };

            context.Machines.Add(machine);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var dto = new CreateTransactionDto
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = DateOnly.FromDateTime(DateTime.Today),
                MovementType = MovementType.Transfer,
                TransactionLines = new List<CreateTransactionLineDto>
                {
                    new() { MachineId = machine.Id },
                    new() { MachineId = machine.Id }
                }
            };

            await Assert.ThrowsAsync<ValidationException>(
                () => service.CreateTransactionAsync(dto));
        }

        [Fact]
        public async Task CreateTransactionAsync_ConcurrentMachineUpdate_ThrowsConflictException()
        {
            // Arrange
            await using var database = await TestDatabase.CreateAsync();
            await using var context = database.CreateContext();

            var origin = new Store
            {
                Name = "Origin"
            };

            var destination = new Store
            {
                Name = "Destination"
            };

            context.Stores.AddRange(origin, destination);
            await context.SaveChangesAsync();

            var machine = new Machine
            {
                Model = "ORIGINAL MODEL",
                StoreId = origin.Id
            };

            context.Machines.Add(machine);
            await context.SaveChangesAsync();

            var service = new TransactionServiceClass(
                context,
                NullLogger<TransactionServiceClass>.Instance);

            var dto = new CreateTransactionDto
            {
                OriginId = origin.Id,
                DestinationId = destination.Id,
                Date = new DateOnly(2026, 1, 15),
                MovementType = Enum.GetValues<MovementType>()
                    .First(value => Convert.ToInt32(value) != 0),
                Temporary = false,
                TransactionLines = new List<CreateTransactionLineDto>
        {
            new CreateTransactionLineDto
            {
                MachineId = machine.Id
            }
        }
            };

            // Simulate another operation updating the machine
            // immediately before this context saves the transaction.
            context.SavingChanges += (_, _) =>
            {
                using var competingContext = database.CreateContext();

                var competingMachine = competingContext.Machines
                    .Single(m => m.Id == machine.Id);

                competingMachine.Model = "UPDATED BY ANOTHER OPERATION";

                competingContext.SaveChanges();
            };

            // Act
            var exception = await Assert.ThrowsAsync<ConflictException>(
                () => service.CreateTransactionAsync(dto));

            // Assert
            Assert.Equal(
                "One or more machines were modified by another operation. " +
                "Please reload the machine information and try again.",
                exception.Message);

            await using var verificationContext = database.CreateContext();

            var savedMachine = await verificationContext.Machines
                .SingleAsync(m => m.Id == machine.Id);

            Assert.Equal("UPDATED BY ANOTHER OPERATION", savedMachine.Model);

            Assert.Equal(
                0,
                await verificationContext.Transactions.CountAsync());
        }

    }
}
