using System.ComponentModel.DataAnnotations;
using StockTransfer.Domain.Entities;

namespace StockTransfer.Application.Dtos
{
    public record CreateProductRequest(
        [Required, StringLength(30)] string Sku,
        [Required, StringLength(150)] string Name);

    public record ProductResponse(int Id, string Sku, string Name)
    {
        public static ProductResponse From(Product product)
        {
            return new ProductResponse(product.Id, product.Sku, product.Name);
        }
    }
}
