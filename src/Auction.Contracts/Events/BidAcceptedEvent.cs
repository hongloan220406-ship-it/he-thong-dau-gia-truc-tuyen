namespace Auction.Contracts.Events;

// Sự kiện phát ra sau khi một lượt trả giá hợp lệ đã được lưu vào CSDL
public record BidAcceptedEvent(
    Guid EventId,
    Guid CorrelationId,
    DateTimeOffset OccurredAt,
    Guid AuctionId,
    Guid BidId,
    Guid BidderId,
    string BidderName,
    decimal Amount,
    decimal CurrentPrice,
    int BidCount,
    DateTimeOffset BidTime) : IIntegrationEvent;