using StockTransfer.Domain.Exceptions;

namespace StockTransfer.Domain.Entities
{
    public class Store
    {
        public int Id { get; private set; }
        public string Code { get; private set; } = string.Empty;
        public string Name { get; private set; } = string.Empty;
        public string City { get; private set; } = string.Empty;

        private Store()
        {
        }

        public Store(string code, string name, string city)
        {
            Code = Required(code, "code").ToUpperInvariant();
            Name = Required(name, "name");
            City = Required(city, "city");
        }

        public bool IsInSameCityAs(Store other)
        {
            return string.Equals(City, other.City, StringComparison.OrdinalIgnoreCase);
        }

        private static string Required(string value, string field)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DomainException($"The store {field} is required.");

            return value.Trim();
        }
    }
}
