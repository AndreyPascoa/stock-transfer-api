using StockTransfer.Domain.Entities;

namespace StockTransfer.Domain.Exceptions
{
    public class InvalidTransferStateException : DomainException
    {
        public InvalidTransferStateException(TransferStatus current, string action)
            : base($"Cannot {action} a transfer that is {current}.")
        {
        }
    }
}
