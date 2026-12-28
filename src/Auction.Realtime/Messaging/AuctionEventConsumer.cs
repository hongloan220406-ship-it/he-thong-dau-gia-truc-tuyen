using System.Text.Json;
using Auction.Contracts.Events;
using Auction.Contracts.Messaging;
using Auction.Realtime.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Auction.Realtime.Messaging;

// Nhận sự kiện từ queue auction.hub rồi đẩy xuống các client đang theo dõi phiên
public class AuctionEventConsumer(
    ILogger<AuctionEventConsumer> logger,
    IOptions<RabbitMqOptions> rabbitOptions,
    IHubContext<AuctionHub> hubContext) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Nếu RabbitMQ chưa sẵn sàng lúc khởi động thì thử lại, không để service chết
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await LangNgheAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Chưa kết nối được RabbitMQ, thử lại sau 5 giây");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task LangNgheAsync(CancellationToken ct)
    {
        await using var connection = await rabbitOptions.Value
            .TaoConnectionFactory()
            .CreateConnectionAsync("auction-realtime", ct);

        await using var channel = await connection
            .CreateChannelAsync(cancellationToken: ct);

        await RabbitTopology.DeclareAsync(channel, ct);

        await channel.BasicQosAsync(0, 10, false, ct);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += (_, ea) => XuLyAsync(channel, ea, ct);

        // autoAck = false: chỉ xác nhận sau khi đã đẩy xuống client
        await channel.BasicConsumeAsync(
            RabbitTopology.HubQueue, false, consumer, ct);

        logger.LogInformation(
            "Auction Realtime đang lắng nghe queue {Queue}",
            RabbitTopology.HubQueue);

        await Task.Delay(Timeout.Infinite, ct);
    }

    private async Task XuLyAsync(
        IChannel channel,
        BasicDeliverEventArgs ea,
        CancellationToken ct)
    {
        try
        {
            await DayXuongClientAsync(ea, ct);
            await channel.BasicAckAsync(ea.DeliveryTag, false, ct);
        }
        catch (JsonException ex)
        {
            logger.LogError(
                ex,
                "Thông điệp {MessageId} không đọc được, bỏ qua",
                ea.BasicProperties.MessageId);

            await channel.BasicNackAsync(ea.DeliveryTag, false, false, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(
                ex,
                "Chưa đẩy được thông điệp {MessageId}, đưa lại hàng đợi",
                ea.BasicProperties.MessageId);

            await Task.Delay(TimeSpan.FromSeconds(2), ct);
            await channel.BasicNackAsync(ea.DeliveryTag, false, true, ct);
        }
    }

    private async Task DayXuongClientAsync(BasicDeliverEventArgs ea, CancellationToken ct)
    {
        switch (ea.RoutingKey)
        {
            case RabbitTopology.RoutingBidAccepted:
                {
                    var e = EventSerializer.Deserialize<BidAcceptedEvent>(ea.Body);

                    await hubContext.Clients
                        .Group(AuctionHub.TenNhom(e.AuctionId))
                        .SendAsync(AuctionHub.SuKienBidAccepted, e, ct);

                    logger.LogInformation(
                        "Đã đẩy giá mới {Amount} của phiên {AuctionId} tới nhóm theo dõi (sự kiện {EventId}, correlation {CorrelationId})",
                        e.CurrentPrice, e.AuctionId, e.EventId, e.CorrelationId);

                    break;
                }

            case RabbitTopology.RoutingAuctionClosed:
                {
                    var e = EventSerializer.Deserialize<AuctionClosedEvent>(ea.Body);

                    await hubContext.Clients
                        .Group(AuctionHub.TenNhom(e.AuctionId))
                        .SendAsync(AuctionHub.SuKienAuctionClosed, e, ct);

                    logger.LogInformation(
                        "Đã báo phiên {AuctionId} kết thúc tới nhóm theo dõi (người thắng: {WinnerName})",
                        e.AuctionId, e.WinnerName ?? "không có");

                    break;
                }

            default:
                logger.LogWarning(
                    "Chưa hỗ trợ sự kiện với routing key {RoutingKey}, bỏ qua",
                    ea.RoutingKey);
                break;
        }
    }
}