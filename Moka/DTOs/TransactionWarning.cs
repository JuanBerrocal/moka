
namespace Moka.DTOs
{
    public class TransactionWarning
    {
        public int MachineId { get; set; }

        public int PreviousStoreId { get; set; }

        public int ActualOriginId { get; set; }

        public string Message { get; set; } = string.Empty;
    }
}
