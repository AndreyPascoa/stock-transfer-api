namespace StockTransfer.Domain.Exceptions
{
    public class InsufficientStockException : DomainException
    {
        public InsufficientStockException(int requested, int available)
            : base($"Requested {requested} units, but only {available} are available.")
        {
        }
    }
}
