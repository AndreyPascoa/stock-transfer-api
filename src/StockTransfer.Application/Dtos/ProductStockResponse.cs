namespace StockTransfer.Application.Dtos
{
    /// <summary>Stock of one product in one store, with what the store can still send.</summary>
    /// <param name="PendingOutgoing">Units already requested from this store but not approved yet.</param>
    /// <param name="CanSend">Units the store can send without going below what is available.</param>
    /// <param name="Surplus">Units the store can send and still keep its own minimum.</param>
    public record ProductStockResponse(
        int StoreId,
        string Store,
        string City,
        int Quantity,
        int Reserved,
        int Available,
        int MinimumQuantity,
        int PendingOutgoing,
        int CanSend,
        int Surplus);
}
