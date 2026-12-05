namespace StockTransfer.Domain.Entities
{
    /// <summary>One step in the life of a transfer, kept as an audit trail.</summary>
    public class TransferEvent
    {
        public int Id { get; private set; }
        public int TransferRequestId { get; private set; }
        public TransferStatus Status { get; private set; }
        public DateTimeOffset OccurredAt { get; private set; }
        public string? Note { get; private set; }

        private TransferEvent()
        {
        }

        public TransferEvent(TransferStatus status, DateTimeOffset occurredAt, string? note)
        {
            Status = status;
            OccurredAt = occurredAt;
            Note = note;
        }
    }
}
