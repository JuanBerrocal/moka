
using Microsoft.AspNetCore.Mvc;
using Moka.DTOs;
using Moka.Services;


namespace Moka.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class StoreController : ControllerBase
    {
        private readonly StoreService _storeService;
        private readonly TransactionService _transactionService;
        private readonly MachineService _machineService;
        private readonly ILogger<StoreController> _logger;

        public StoreController(
            StoreService storeService,
            TransactionService transactionService,
            MachineService machineService,
            ILogger<StoreController> logger)
        {
            _storeService = storeService;
            _transactionService = transactionService;
            _machineService = machineService;

            _logger = logger;
        }

        // GET: api/Stores
        [HttpGet]
        public async Task<ActionResult<PagedResult<StoreDto>>> GetStores(
            string? name,
            string? sapCode,
            string? tradeName,
            string? sort,
            string? direction,
            int page = 1,
            int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            var result = await _storeService.GetStoresAsync(
                name,
                sapCode,
                tradeName,
                sort,
                direction,
                page,
                pageSize,
                cancellationToken);

            return Ok(result);
        }

        // POST: api/Stores
        [HttpPost]
        public async Task<ActionResult<StoreDto>> CreateStore(
            CreateStoreDto storeDto,
            CancellationToken cancellationToken)
        {
            var result = await _storeService.CreateStoreAsync(
                storeDto,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetStoreById),
                new { id = result.Id },
                result);
        }

        // POST: api/Stores/import
        [HttpPost("import")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> ImportStores(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file was imported.");

            var importResult =
                await _storeService.ImportStoresAsync(file);

            return Ok(importResult);
        }

        // GET: api/Stores/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<StoreDto>> GetStoreById(
            int id,
            CancellationToken cancellationToken)
        {
            var store = await _storeService.GetStoreByIdAsync(
                id,
                cancellationToken);

            if (store == null)
                return NotFound(new
                {
                    message = $"Store {id} not found."
                });

            return Ok(store);
        }

        // PUT: api/Stores/{id}
        [HttpPut("{id}")]
        public async Task<ActionResult> UpdateStore(
            int id,
            UpdateStoreDto updatedStoreDto,
            CancellationToken cancellationToken)
        {
            var updated = await _storeService.UpdateStoreAsync(
                id,
                updatedStoreDto,
                cancellationToken);

            if (!updated)
                return NotFound();

            return NoContent();
        }

        // DELETE: api/Stores/{id}
        [HttpDelete("{id:int}")]
        public async Task<ActionResult> DeleteStore(
            int id,
            CancellationToken cancellationToken)
        {
            var result = await _storeService.DeleteStoreAsync(
                id,
                cancellationToken);

            return result switch
            {
                StoreDeletionResult.Deleted =>
                    NoContent(),

                StoreDeletionResult.NotFound =>
                    NotFound(),

                StoreDeletionResult.HasMachines =>
                    Conflict(
                        "Cannot delete this store because machines are currently assigned to it."),

                StoreDeletionResult.HasTransactions =>
                    Conflict(
                        "Cannot delete this store because it is referenced by historical transactions."),

                _ => StatusCode(500)
            };
        }

        // GET: api/Stores/{id}/transactions
        [HttpGet("{id:int}/transactions")]
        public async Task<ActionResult<List<TransactionDto>>> GetStoreTransactions(
            int id,
            CancellationToken cancellationToken)
        {
            _logger.LogInformation(
                "Retrieving transactions for store {StoreId}.", id);

            var transactions =
                await _transactionService.GetTransactionsByStoreIdAsync(
                    id,
                    cancellationToken);

            return Ok(transactions);
        }

        // GET: api/Stores/{id}/machines
        [HttpGet("{id:int}/machines")]
        public async Task<ActionResult<List<MachineDto>>> GetStoreMachines(
            int id,
            CancellationToken cancellationToken)
        {
            _logger.LogInformation(
                "Retrieving machines for store {StoreId}.", id);

            var machines =
                await _machineService.GetMachinesByStoreIdAsync(
                    id,
                    cancellationToken);

            return Ok(machines);
        }
    }
}
