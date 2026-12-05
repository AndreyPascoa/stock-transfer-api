namespace StockTransfer.Application.Dtos
{
    public record SuggestedSourceResponse(int OriginStoreId, string OriginStore, string City, bool SameCity, int Quantity);

    public record ReplenishmentSuggestionResponse(
        int ProductId,
        string Sku,
        string Product,
        int StoreId,
        string Store,
        int Available,
        int Incoming,
        int MinimumQuantity,
        int Shortage,
        IReadOnlyList<SuggestedSourceResponse> Sources,
        int Uncovered);
}
