
using Microsoft.AspNetCore.Mvc;
using Moka.DTOs;
using Moka.Services;

namespace Moka.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MachinesController : ControllerBase
    {
        private readonly MachineService _machineService;
        private readonly TransactionService _transactionService;
        private readonly ILogger<MachinesController> _logger;

        public MachinesController(
            MachineService machineService,
            TransactionService transactionService,
            ILogger<MachinesController> logger)
        {
            _machineService = machineService;
            _transactionService = transactionService;
            _logger = logger;
        }

        // GET: api/Machines
        [HttpGet]
        public async Task<ActionResult<PagedResult<MachineDto>>> GetMachines(
            [FromQuery] MachineQueryDto query,
            CancellationToken cancellationToken)
        {
            var result = await _machineService.GetMachinesAsync(
                query,
                cancellationToken);

            return Ok(result);
        }

        // GET: api/Machines/{id}
        [HttpGet("{id:int}")]
        public async Task<ActionResult<MachineDto>> GetMachineById(
            int id,
            CancellationToken cancellationToken)
        {
            var machine = await _machineService.GetMachineByIdAsync(
                id,
                cancellationToken);

            if (machine == null)
                return NotFound(new
                {
                    message = $"Machine {id} not found."
                });

            return Ok(machine);
        }

        // POST: api/Machines
        [HttpPost]
        public async Task<ActionResult<MachineDto>> CreateMachine(
            CreateMachineDto machineDto,
            CancellationToken cancellationToken)
        {
            var result = await _machineService.CreateMachineAsync(
                machineDto,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetMachineById),
                new { id = result.Id },
                result);
        }

        // PUT: api/Machines/{id}
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateMachine(
            int id,
            UpdateMachineDto updatedMachineDto,
            CancellationToken cancellationToken)
        {
            await _machineService.UpdateMachineAsync(
                id,
                updatedMachineDto,
                cancellationToken);

            return NoContent();
        }

        // DELETE: api/Machines/{id}
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteMachine(
            int id,
            CancellationToken cancellationToken)
        {
            await _machineService.DeleteMachineAsync(
                id,
                cancellationToken);

            return NoContent();
        }

        // GET: api/Machines/Transactions/{machineId}
        [HttpGet("Transactions/{machineId:int}")]
        public async Task<ActionResult<List<TransactionDto>>>
            GetTransactionsByMachineId(
                int machineId,
                CancellationToken cancellationToken)
        {
            _logger.LogInformation(
                "Retrieving transactions for machine {MachineId}.",
                machineId);

            var transactions =
                await _transactionService.GetTransactionsByMachineIdAsync(
                    machineId,
                    cancellationToken);

            return Ok(transactions);
        }
    }
}
