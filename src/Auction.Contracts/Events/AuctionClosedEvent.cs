namespace Auction.Contracts.Events;

// Sự kiện phát ra khi một phiên đấu giá kết thúc.
// WinnerId và WinnerName để trống nếu không có người thắng (BR-10).
public record AuctionClosedEvent(
    Guid EventId,
    Guid CorrelationId,
    DateTimeOffset OccurredAt,
    Guid AuctionId,
    string ProductName,
    Guid? WinnerId,
    string? WinnerName,
    decimal FinalPrice,
    int BidCount,
    DateTimeOffset ClosedAt) : IIntegrationEvent;