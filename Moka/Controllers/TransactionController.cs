
using Microsoft.AspNetCore.Mvc;
using Moka.DTOs;
using Moka.Services;

namespace Moka.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TransactionsController : ControllerBase
    {
        private readonly TransactionService _transactionService;
        private readonly ILogger<TransactionsController> _logger;

        public TransactionsController(
            TransactionService transactionService,
            ILogger<TransactionsController> logger)
        {
            _transactionService = transactionService;
            _logger = logger;
        }

        // GET: api/Transactions
        [HttpGet]
        public async Task<ActionResult<PagedResult<TransactionDto>>> GetTransactions(
            [FromQuery] TransactionQueryDto filters,
            CancellationToken cancellationToken)
        {
            _logger.LogInformation("Retrieving all transactions.");

            var transactions = await _transactionService.GetTransactionsAsync(
                filters,
                cancellationToken);

            return Ok(transactions);
        }

        // GET: api/Transactions/{id}
        [HttpGet("{id:int}")]
        public async Task<ActionResult<TransactionDto>> GetTransactionById(
            int id,
            CancellationToken cancellationToken)
        {
            _logger.LogInformation(
                "Retrieving transaction {TransactionId}.", id);

            var transaction = await _transactionService.GetTransactionByIdAsync(
                id,
                cancellationToken);

            if (transaction == null)
                return NotFound(new { message = $"Transaction {id} not found." });

            return Ok(transaction);
        }

        // POST: api/Transactions
        [HttpPost]
        public async Task<ActionResult<CreateTransactionResult>>
            CreateTransaction(
                [FromBody] CreateTransactionDto transactionDto,
                CancellationToken cancellationToken)
        {
            _logger.LogInformation("Creating a new transaction.");

            var result = await _transactionService.CreateTransactionAsync(
                transactionDto,
                cancellationToken);

            _logger.LogInformation(
                "Transaction {TransactionId} created successfully.",
                result.TransactionId);

            return CreatedAtAction(
                nameof(GetTransactionById),
                new { id = result.TransactionId },
                result);
        }
    }
}
