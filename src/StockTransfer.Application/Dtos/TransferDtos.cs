using System.ComponentModel.DataAnnotations;
using StockTransfer.Domain.Entities;

namespace StockTransfer.Application.Dtos
{
    public record CreateTransferRequest(
        [Range(1, int.MaxValue)] int ProductId,
        [Range(1, int.MaxValue)] int OriginStoreId,
        [Range(1, int.MaxValue)] int DestinationStoreId,
        [Range(1, int.MaxValue)] int Quantity,
        [StringLength(500)] string? Note);

    public record RejectTransferRequest([Required, StringLength(500)] string Reason);

    public record TransferEventResponse(TransferStatus Status, DateTimeOffset OccurredAt, string? Note);

    public record TransferResponse(
        int Id,
        int ProductId,
        string Sku,
        int OriginStoreId,
        string OriginStore,
        int DestinationStoreId,
        string DestinationStore,
        int Quantity,
        TransferStatus Status,
        DateTimeOffset RequestedAt,
        DateTimeOffset UpdatedAt,
        IReadOnlyList<TransferEventResponse> History);
}
