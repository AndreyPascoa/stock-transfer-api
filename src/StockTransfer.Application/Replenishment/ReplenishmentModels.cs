namespace StockTransfer.Application.Replenishment
{
    /// <summary>Stock of a product in a store, as the planner sees it.</summary>
    public record StockPosition(int StoreId, int ProductId, int Available, int MinimumQuantity);

    public record StoreLocation(int StoreId, string City);

    /// <summary>A transfer that is still open. Only requested ones have not reserved stock yet.</summary>
    public record OpenTransfer(int ProductId, int OriginStoreId, int DestinationStoreId, int Quantity, bool IsReserved);

    public record SuggestedSource(int OriginStoreId, int Quantity, bool SameCity);

    public record ReplenishmentSuggestion(
        int ProductId,
        int StoreId,
        int Available,
        int Incoming,
        int MinimumQuantity,
        int Shortage,
        IReadOnlyList<SuggestedSource> Sources)
    {
        public int Uncovered => Shortage - Sources.Sum(source => source.Quantity);
    }
}
