using StockTransfer.Domain.Entities;
using StockTransfer.Domain.Exceptions;

namespace StockTransfer.UnitTests
{
    public class TransferRequestTests
    {
        private static readonly DateTimeOffset Now = new DateTimeOffset(2026, 1, 5, 8, 0, 0, TimeSpan.Zero);

        private readonly StockItem _origin = new StockItem(storeId: 1, productId: 7, quantity: 100, minimumQuantity: 0);
        private readonly StockItem _destination = new StockItem(storeId: 2, productId: 7, quantity: 5, minimumQuantity: 0);

        [Fact]
        public void GoesThroughTheWholeLifecycle()
        {
            TransferRequest transfer = NewTransfer(30);

            transfer.Approve(_origin, Now.AddHours(1));
            Assert.Equal(30, _origin.Reserved);

            transfer.Ship(_origin, Now.AddHours(2));
            Assert.Equal(70, _origin.Quantity);
            Assert.Equal(0, _origin.Reserved);

            transfer.Receive(_destination, Now.AddHours(5));
            Assert.Equal(35, _destination.Quantity);

            Assert.Equal(TransferStatus.Received, transfer.Status);
            Assert.Equal(
                new[] { TransferStatus.Requested, TransferStatus.Approved, TransferStatus.InTransit, TransferStatus.Received },
                transfer.History.Select(step => step.Status));
        }

        [Fact]
        public void CannotShipBeforeApproval()
        {
            TransferRequest transfer = NewTransfer(10);

            Assert.Throws<InvalidTransferStateException>(() => transfer.Ship(_origin, Now));
        }

        [Fact]
        public void CancellingAnApprovedTransferGivesTheReservationBack()
        {
            TransferRequest transfer = NewTransfer(25);
            transfer.Approve(_origin, Now);

            transfer.Cancel(_origin, Now.AddMinutes(10));

            Assert.Equal(TransferStatus.Cancelled, transfer.Status);
            Assert.Equal(0, _origin.Reserved);
            Assert.Equal(100, _origin.Available);
        }

        [Fact]
        public void CannotCancelAfterShipping()
        {
            TransferRequest transfer = NewTransfer(10);
            transfer.Approve(_origin, Now);
            transfer.Ship(_origin, Now);

            Assert.Throws<InvalidTransferStateException>(() => transfer.Cancel(_origin, Now));
        }

        [Fact]
        public void RejectionNeedsAReason()
        {
            TransferRequest transfer = NewTransfer(10);

            Assert.Throws<DomainException>(() => transfer.Reject(" ", Now));

            transfer.Reject("Stock is reserved for a big customer order", Now);
            Assert.Equal(TransferStatus.Rejected, transfer.Status);
            Assert.Equal("Stock is reserved for a big customer order", transfer.History[^1].Note);
        }

        [Fact]
        public void OriginAndDestinationMustBeDifferent()
        {
            Assert.Throws<DomainException>(() => new TransferRequest(7, 1, 1, 10, Now, null));
        }

        [Fact]
        public void RefusesStockFromAnotherStore()
        {
            TransferRequest transfer = NewTransfer(10);

            Assert.Throws<DomainException>(() => transfer.Approve(_destination, Now));
        }

        private static TransferRequest NewTransfer(int quantity)
        {
            return new TransferRequest(productId: 7, originStoreId: 1, destinationStoreId: 2, quantity, Now, note: null);
        }
    }
}
