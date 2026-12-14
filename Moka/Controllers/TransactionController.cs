using Microsoft.AspNetCore.Mvc;
using Moka.Models;
using Moka.Data;
using Moka.DTOs;
using Moka.Services;
using Microsoft.EntityFrameworkCore;
using System.Threading;



namespace Moka.Controllers
{
    [ApiController]
    [Route("api/[Controller]")]
    public class TransactionsController : ControllerBase
    {

        private readonly MokaDbContext _mokaDbContext;
        private readonly ILogger<TransactionsController> _mokaLogger;
        private readonly TransactionService _transactionService;

        public TransactionsController(MokaDbContext mokaDbContext, ILogger<TransactionsController> mokaLogger, TransactionService transactionService)
        {
            _mokaDbContext = mokaDbContext;

            _mokaLogger = mokaLogger;
            _transactionService = transactionService;
        }

        [HttpGet]
        public async Task<ActionResult<PagedResult<TransactionDto>>> GetTransactions([FromQuery] TransactionQueryDto filters, CancellationToken cancellationToken)
        {
            _mokaLogger.LogInformation("Retrieving all transactions.");

            var transactions = await _transactionService.GetTransactionsAsync(filters, cancellationToken);
            return Ok(transactions);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<TransactionDto>> GetTransactionById(
            int id,
            CancellationToken cancellationToken)
        {
            _mokaLogger.LogInformation(
                "Retrieving transaction {TransactionId}.", id);

            var transaction = await _transactionService.GetTransactionByIdAsync(
                id, cancellationToken);

            if (transaction == null)
                return NotFound();

            return Ok(transaction);
        }


        [HttpPost]
        public async Task<ActionResult<TransactionService.CreateTransactionResult>> CreateTransaction([FromBody]CreateTransactionDto transactionDto, CancellationToken cancellationToken)
        {

            _mokaLogger.LogInformation("Creating a new transaction.");

            var result = await _transactionService.CreateTransactionAsync(transactionDto, cancellationToken);
                        
            return CreatedAtAction(
                nameof(GetTransactionById),
                new { id = result.TransactionId },
                result);
        }
        
    }
}
