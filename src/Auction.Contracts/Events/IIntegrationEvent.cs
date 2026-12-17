namespace Auction.Contracts.Events;

// Thông tin chung của mọi sự kiện gửi qua RabbitMQ
public interface IIntegrationEvent
{
    // Mã duy nhất của sự kiện, dùng để chống xử lý trùng
    Guid EventId { get; }

    // Mã dùng để lần theo một luồng xử lý qua nhiều service trong log
    Guid CorrelationId { get; }

    DateTimeOffset OccurredAt { get; }
}