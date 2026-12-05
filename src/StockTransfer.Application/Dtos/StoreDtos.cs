using System.ComponentModel.DataAnnotations;
using StockTransfer.Domain.Entities;

namespace StockTransfer.Application.Dtos
{
    public record CreateStoreRequest(
        [Required, StringLength(10)] string Code,
        [Required, StringLength(100)] string Name,
        [Required, StringLength(100)] string City);

    public record StoreResponse(int Id, string Code, string Name, string City)
    {
        public static StoreResponse From(Store store)
        {
            return new StoreResponse(store.Id, store.Code, store.Name, store.City);
        }
    }
}
