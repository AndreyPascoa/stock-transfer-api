namespace StockTransfer.Domain.Exceptions
{
    /// <summary>A business rule was broken by the request.</summary>
    public class DomainException : Exception
    {
        public DomainException(string message) : base(message)
        {
        }
    }
}
