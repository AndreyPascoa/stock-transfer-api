using StockTransfer.Domain.Exceptions;

namespace StockTransfer.Domain.Entities
{
    public class Product
    {
        public int Id { get; private set; }
        public string Sku { get; private set; } = string.Empty;
        public string Name { get; private set; } = string.Empty;

        private Product()
        {
        }

        public Product(string sku, string name)
        {
            if (string.IsNullOrWhiteSpace(sku) || string.IsNullOrWhiteSpace(name))
                throw new DomainException("The product SKU and name are required.");

            Sku = sku.Trim().ToUpperInvariant();
            Name = name.Trim();
        }
    }
}
