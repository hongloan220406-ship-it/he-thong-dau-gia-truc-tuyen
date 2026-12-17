using RabbitMQ.Client;

namespace Auction.Contracts.Messaging;

// Tên exchange, queue, routing key dùng chung cho mọi service
public static class RabbitTopology
{
    public const string Exchange = "auction.events";

    public const string RoutingBidAccepted = "auction.bid-accepted";
    public const string RoutingAuctionClosed = "auction.closed";

    // Mỗi consumer có một queue riêng, nên mọi sự kiện đều đến cả hai nơi
    public const string HubQueue = "auction.hub";
    public const string AuditQueue = "auction.audit";

    // Service nào khởi động trước thì khai báo luôn toàn bộ hạ tầng.
    // Khai báo nhiều lần là an toàn nếu cấu hình giống nhau.
    public static async Task DeclareAsync(
        IChannel channel,
        CancellationToken ct = default)
    {
        await channel.ExchangeDeclareAsync(
            Exchange,
            ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: ct);

        foreach (var queue in new[] { HubQueue, AuditQueue })
        {
            await channel.QueueDeclareAsync(
                queue,
                durable: true,
                exclusive: false,
                autoDelete: false,
                cancellationToken: ct);

            await channel.QueueBindAsync(
                queue,
                Exchange,
                "auction.#",
                cancellationToken: ct);
        }
    }
}