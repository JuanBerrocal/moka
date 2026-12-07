using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moka.Data;
using Moka.DTOs;
using Moka.Models;
using Moka.Models.Enums;
using Moka.Services;
using System.Reflection.Metadata.Ecma335;

namespace Moka.Controllers
{
    [ApiController]
    [Route("api/[Controller]")]
    public class MachinesController : ControllerBase
    {

        private readonly MokaDbContext _mokaDbContext;
        private ILogger<MachinesController> _mokaLogger;
        private readonly TransactionService _transactionService;

        public MachinesController(MokaDbContext mokaDbContext, ILogger<MachinesController> logger, TransactionService transactionService) {

            _mokaDbContext = mokaDbContext;
            _mokaLogger = logger;
            _transactionService = transactionService;

        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<MachineDto>>> GetMachines() {
            IQueryable<Machine> query = _mokaDbContext.Machines.AsNoTracking();

            var machines = await query.Select(m => new MachineDto {
                Id = m.Id,
                Model = m.Model,
                Serial = m.Serial,
                SapCode = m.SapCode,
                Asset = m.Asset,
                Type = m.Type,
                PurchaseDate = m.PurchaseDate,
                State = m.State,
                StoreId = m.StoreId,
                Assignment = m.Assignment,
                IsExternal = m.IsExternal,
                Notes = m.Notes
            }).ToListAsync();

            var result = machines;

            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<MachineDto>> GetMachineById(int id)
        {

            _mokaLogger.LogWarning("Looking for machine {id}", id);
            var machine = await _mokaDbContext.Machines.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);

            if (machine == null)
            {
                _mokaLogger.LogInformation("Machine {id} not found.", id);
                return NotFound(new { message = "Machine not found." });
            }

            var result = new MachineDto {
                Id = machine.Id,
                Model = machine.Model,
                Serial = machine.Serial,
                SapCode = machine.SapCode,
                Asset = machine.Asset,
                Type = machine.Type,
                PurchaseDate = machine.PurchaseDate,
                State = machine.State,
                StoreId = machine.StoreId,
                Assignment = machine.Assignment,
                IsExternal = machine.IsExternal,
                Notes = machine.Notes
            };

            return Ok(result);
        }

        [HttpPost]
        public async Task<ActionResult<MachineDto>> CreateMachine(CreateMachineDto machine) {

            _mokaLogger.LogInformation("Creating a new machine.");

            var newMachine = new Machine {
                Model = machine.Model.Trim().ToUpper(),
                Serial = machine.Serial?.Trim().ToUpper(),
                SapCode = machine.SapCode?.Trim().ToUpper(),
                Asset = machine.Asset?.Trim().ToUpper(),
                Type = machine.Type,
                PurchaseDate = machine.PurchaseDate,
                State = machine.State,
                StoreId = machine.StoreId,
                Assignment = machine.Assignment?.Trim().ToUpper(),
                IsExternal = machine.IsExternal,
                Notes = machine.Notes?.Trim()
            };

            _mokaDbContext.Add(newMachine);

            await _mokaDbContext.SaveChangesAsync();

            var result = new MachineDto { 
                Id = newMachine.Id,
                Model = newMachine.Model,
                Serial = newMachine.Serial,
                SapCode = newMachine.SapCode,
                Asset = newMachine.Asset,
                Type = newMachine.Type,
                PurchaseDate = newMachine.PurchaseDate,
                State = newMachine.State,
                StoreId = newMachine.StoreId,
                Assignment = newMachine.Assignment,
                IsExternal = newMachine.IsExternal,
                Notes = newMachine.Notes?.Trim()
            };

            return CreatedAtAction(nameof(GetMachineById), new { id = newMachine.Id}, result);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult> UpdateMachine(int id, UpdateMachineDto updatedMachine)
        {
            _mokaLogger.LogWarning("Updating machine {id}", id);

            var machine = await _mokaDbContext.Machines.FindAsync(id);

            if (machine == null)
            {
                _mokaLogger.LogWarning("Machine {id} to be updated not found.", id);
                return NotFound();
            }

            machine.Model = updatedMachine.Model.Trim().ToUpper();
            machine.Serial = updatedMachine.Serial;
            machine.SapCode = updatedMachine.SapCode?.Trim().ToUpper();
            machine.Asset = updatedMachine.Asset?.Trim().ToUpper();
            machine.Type = updatedMachine.Type;
            machine.PurchaseDate = updatedMachine.PurchaseDate;
            machine.State = updatedMachine.State;
            machine.StoreId = updatedMachine.StoreId;
            machine.Assignment = updatedMachine.Assignment?.Trim().ToUpper();
            machine.IsExternal = updatedMachine.IsExternal;
            machine.Notes = updatedMachine.Notes?.Trim();

            _mokaDbContext.Update(machine);

            await _mokaDbContext.SaveChangesAsync();
            _mokaLogger.LogInformation("Machine {Id} updated", id);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult> DeleteMachine(
            int id,
            CancellationToken cancellationToken)
        {
            _mokaLogger.LogInformation("Deleting machine {MachineId}.", id);

            if (id <= 0)
                return BadRequest("Invalid machine ID.");

            var machine = await _mokaDbContext.Machines
                .FindAsync(new object[] { id }, cancellationToken);

            if (machine == null)
            {
                _mokaLogger.LogWarning(
                    "Machine {MachineId} to be deleted not found.", id);

                return NotFound();
            }

            // Check whether the machine appears in historical transactions.
            var hasTransactions = await _mokaDbContext.TransactionLines
                .AnyAsync(tl => tl.MachineId == id, cancellationToken);

            if (hasTransactions)
            {
                _mokaLogger.LogWarning(
                    "Machine {MachineId} cannot be deleted because it has transaction history.",
                    id);

                return Conflict(
                    "Cannot delete this machine because it is referenced by historical transactions.");
            }

            _mokaDbContext.Machines.Remove(machine);

            await _mokaDbContext.SaveChangesAsync(cancellationToken);

            _mokaLogger.LogInformation("Machine {MachineId} deleted.", id);

            return NoContent();
        }


        [HttpGet("Transactions/{machineId:int}")]
        public async Task<ActionResult<List<TransactionDto>>> GetTransactionsByMachineId(
            int machineId,
            CancellationToken cancellationToken)
        {
            _mokaLogger.LogInformation(
                "Retrieving transactions for machine {MachineId}.",
                machineId);

            var transactions = await _transactionService.GetTransactionsByMachineIdAsync(
                machineId,
                cancellationToken);

            return Ok(transactions);
        }

    }
}
