using StockTransfer.Domain.Exceptions;

namespace StockTransfer.Domain.Entities
{
    /// <summary>
    /// Moves units of a product from one store to another:
    /// Requested -> Approved (units reserved) -> InTransit (units left the origin) -> Received.
    /// A request can be rejected before approval and cancelled before it ships.
    /// </summary>
    public class TransferRequest
    {
        private readonly List<TransferEvent> _history = new List<TransferEvent>();

        public int Id { get; private set; }
        public int ProductId { get; private set; }
        public int OriginStoreId { get; private set; }
        public int DestinationStoreId { get; private set; }
        public int Quantity { get; private set; }
        public TransferStatus Status { get; private set; }
        public DateTimeOffset RequestedAt { get; private set; }
        public DateTimeOffset UpdatedAt { get; private set; }
        public Guid Version { get; private set; } = Guid.NewGuid();

        public IReadOnlyList<TransferEvent> History => _history;

        public bool IsOpen => Status is TransferStatus.Requested or TransferStatus.Approved or TransferStatus.InTransit;

        private TransferRequest()
        {
        }

        public TransferRequest(int productId, int originStoreId, int destinationStoreId, int quantity, DateTimeOffset now, string? note)
        {
            if (originStoreId == destinationStoreId)
                throw new DomainException("Origin and destination must be different stores.");

            if (quantity <= 0)
                throw new DomainException("The quantity must be greater than zero.");

            ProductId = productId;
            OriginStoreId = originStoreId;
            DestinationStoreId = destinationStoreId;
            Quantity = quantity;
            RequestedAt = now;
            ChangeStatus(TransferStatus.Requested, now, note);
        }

        public void Approve(StockItem originStock, DateTimeOffset now)
        {
            EnsureStatus(TransferStatus.Requested, "approve");
            EnsureStockOf(originStock, OriginStoreId);

            originStock.Reserve(Quantity);
            ChangeStatus(TransferStatus.Approved, now, null);
        }

        public void Ship(StockItem originStock, DateTimeOffset now)
        {
            EnsureStatus(TransferStatus.Approved, "ship");
            EnsureStockOf(originStock, OriginStoreId);

            originStock.Dispatch(Quantity);
            ChangeStatus(TransferStatus.InTransit, now, null);
        }

        public void Receive(StockItem destinationStock, DateTimeOffset now)
        {
            EnsureStatus(TransferStatus.InTransit, "receive");
            EnsureStockOf(destinationStock, DestinationStoreId);

            destinationStock.Receive(Quantity);
            ChangeStatus(TransferStatus.Received, now, null);
        }

        public void Reject(string reason, DateTimeOffset now)
        {
            EnsureStatus(TransferStatus.Requested, "reject");

            if (string.IsNullOrWhiteSpace(reason))
                throw new DomainException("Tell the requesting store why the transfer was rejected.");

            ChangeStatus(TransferStatus.Rejected, now, reason.Trim());
        }

        public void Cancel(StockItem? originStock, DateTimeOffset now)
        {
            if (Status is not (TransferStatus.Requested or TransferStatus.Approved))
                throw new InvalidTransferStateException(Status, "cancel");

            if (Status == TransferStatus.Approved)
            {
                if (originStock is null)
                    throw new DomainException("The origin stock is needed to release the reservation.");

                EnsureStockOf(originStock, OriginStoreId);
                originStock.ReleaseReservation(Quantity);
            }

            ChangeStatus(TransferStatus.Cancelled, now, null);
        }

        private void EnsureStatus(TransferStatus expected, string action)
        {
            if (Status != expected)
                throw new InvalidTransferStateException(Status, action);
        }

        private void EnsureStockOf(StockItem stock, int storeId)
        {
            if (stock.StoreId != storeId || stock.ProductId != ProductId)
                throw new DomainException("The stock does not belong to this transfer.");
        }

        private void ChangeStatus(TransferStatus status, DateTimeOffset now, string? note)
        {
            Status = status;
            UpdatedAt = now;
            Version = Guid.NewGuid();
            _history.Add(new TransferEvent(status, now, note));
        }
    }
}
