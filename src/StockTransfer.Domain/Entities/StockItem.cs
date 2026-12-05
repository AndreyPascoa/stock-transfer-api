using StockTransfer.Domain.Exceptions;

namespace StockTransfer.Domain.Entities
{
    /// <summary>
    /// Stock of one product in one store. Reserved units belong to approved transfers
    /// that have not left the store yet, so they cannot be promised again.
    /// </summary>
    public class StockItem
    {
        public int Id { get; private set; }
        public int StoreId { get; private set; }
        public int ProductId { get; private set; }
        public int Quantity { get; private set; }
        public int Reserved { get; private set; }
        public int MinimumQuantity { get; private set; }

        /// <summary>Changes on every update so two requests cannot save over each other.</summary>
        public Guid Version { get; private set; } = Guid.NewGuid();

        public int Available => Quantity - Reserved;

        /// <summary>Units the store can give away and still keep its minimum.</summary>
        public int Surplus => Math.Max(0, Available - MinimumQuantity);

        public bool IsBelowMinimum => Available < MinimumQuantity;

        private StockItem()
        {
        }

        public StockItem(int storeId, int productId, int quantity, int minimumQuantity)
        {
            StoreId = storeId;
            ProductId = productId;
            Adjust(quantity, minimumQuantity);
        }

        public static StockItem Empty(int storeId, int productId)
        {
            return new StockItem(storeId, productId, 0, 0);
        }

        public void Adjust(int quantity, int minimumQuantity)
        {
            if (quantity < 0 || minimumQuantity < 0)
                throw new DomainException("Quantity and minimum cannot be negative.");

            if (quantity < Reserved)
                throw new DomainException($"There are {Reserved} units reserved for transfers. The quantity cannot be lower than that.");

            Quantity = quantity;
            MinimumQuantity = minimumQuantity;
            Touch();
        }

        public void Reserve(int units)
        {
            EnsurePositive(units);

            if (units > Available)
                throw new InsufficientStockException(units, Available);

            Reserved += units;
            Touch();
        }

        public void ReleaseReservation(int units)
        {
            EnsurePositive(units);
            Reserved = Math.Max(0, Reserved - units);
            Touch();
        }

        public void Dispatch(int reservedUnits)
        {
            EnsurePositive(reservedUnits);

            if (reservedUnits > Reserved)
                throw new DomainException("Only reserved units can leave the store.");

            Reserved -= reservedUnits;
            Quantity -= reservedUnits;
            Touch();
        }

        public void Receive(int units)
        {
            EnsurePositive(units);
            Quantity += units;
            Touch();
        }

        private void Touch()
        {
            Version = Guid.NewGuid();
        }

        private static void EnsurePositive(int units)
        {
            if (units <= 0)
                throw new DomainException("The number of units must be greater than zero.");
        }
    }
}
