namespace StockTransfer.Domain.Entities
{
    public enum TransferStatus
    {
        Requested,
        Approved,
        InTransit,
        Received,
        Rejected,
        Cancelled
    }
}
