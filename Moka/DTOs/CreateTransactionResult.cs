
using static Moka.Services.TransactionService;

namespace Moka.DTOs
{
    public class CreateTransactionResult
    {
        public int TransactionId { get; set; }

        public List<TransactionWarning> Warnings { get; set; } = new();
    }
}
