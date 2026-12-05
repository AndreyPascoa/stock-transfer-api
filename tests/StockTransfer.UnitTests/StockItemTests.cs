using StockTransfer.Domain.Entities;
using StockTransfer.Domain.Exceptions;

namespace StockTransfer.UnitTests
{
    public class StockItemTests
    {
        [Fact]
        public void ReservedUnitsAreNoLongerAvailable()
        {
            StockItem stock = new StockItem(storeId: 1, productId: 1, quantity: 100, minimumQuantity: 30);

            stock.Reserve(40);

            Assert.Equal(100, stock.Quantity);
            Assert.Equal(60, stock.Available);
            Assert.Equal(30, stock.Surplus);
        }

        [Fact]
        public void CannotReserveMoreThanAvailable()
        {
            StockItem stock = new StockItem(1, 1, quantity: 10, minimumQuantity: 0);
            stock.Reserve(8);

            Assert.Throws<InsufficientStockException>(() => stock.Reserve(3));
        }

        [Fact]
        public void DispatchRemovesReservedUnitsFromTheStore()
        {
            StockItem stock = new StockItem(1, 1, quantity: 50, minimumQuantity: 0);
            stock.Reserve(20);

            stock.Dispatch(20);

            Assert.Equal(30, stock.Quantity);
            Assert.Equal(0, stock.Reserved);
        }

        [Fact]
        public void CountedQuantityCannotBeLowerThanReservedUnits()
        {
            StockItem stock = new StockItem(1, 1, quantity: 50, minimumQuantity: 0);
            stock.Reserve(20);

            Assert.Throws<DomainException>(() => stock.Adjust(quantity: 10, minimumQuantity: 0));
        }

        [Fact]
        public void EveryChangeCreatesANewVersion()
        {
            StockItem stock = new StockItem(1, 1, quantity: 50, minimumQuantity: 0);
            Guid before = stock.Version;

            stock.Reserve(1);

            Assert.NotEqual(before, stock.Version);
        }

        [Fact]
        public void IsBelowMinimumWhenAvailableIsLowerThanTheMinimum()
        {
            StockItem stock = new StockItem(1, 1, quantity: 50, minimumQuantity: 40);

            stock.Reserve(20);

            Assert.True(stock.IsBelowMinimum);
            Assert.Equal(0, stock.Surplus);
        }
    }
}
