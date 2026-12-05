namespace StockTransfer.Application.Exceptions
{
    public class NotFoundException : Exception
    {
        public NotFoundException(string resource, object id) : base($"{resource} {id} was not found.")
        {
        }
    }
}
