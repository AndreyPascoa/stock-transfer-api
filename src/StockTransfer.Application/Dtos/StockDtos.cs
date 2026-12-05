using System.ComponentModel.DataAnnotations;
using StockTransfer.Domain.Entities;

namespace StockTransfer.Application.Dtos
{
    public record SetStockRequest(
        [Range(0, int.MaxValue)] int Quantity,
        [Range(0, int.MaxValue)] int MinimumQuantity);

    public record StockItemResponse(
        int StoreId,
        int ProductId,
        string Sku,
        string Product,
        int Quantity,
        int Reserved,
        int Available,
        int MinimumQuantity,
        bool BelowMinimum)
    {
        public static StockItemResponse From(StockItem stock, Product product)
        {
            return new StockItemResponse(
                stock.StoreId,
                stock.ProductId,
                product.Sku,
                product.Name,
                stock.Quantity,
                stock.Reserved,
                stock.Available,
                stock.MinimumQuantity,
                stock.IsBelowMinimum);
        }
    }
}
