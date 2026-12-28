using System.Text.Json;
using Auction.Contracts.Events;
using Auction.Contracts.Messaging;
using Microsoft.Extensions.Options;
using Npgsql;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Audit.Worker;

public class Worker(
    ILogger<Worker> logger,
    IOptions<RabbitMqOptions> rabbitOptions,
    NpgsqlDataSource dataSource) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Nếu RabbitMQ chưa sẵn sàng lúc khởi động thì thử lại, không để worker chết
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
            .CreateConnectionAsync("audit-worker", ct);

        await using var channel = await connection
            .CreateChannelAsync(cancellationToken: ct);

        await RabbitTopology.DeclareAsync(channel, ct);

        // Mỗi lần nhận tối đa 10 thông điệp chưa được xác nhận
        await channel.BasicQosAsync(0, 10, false, ct);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += (_, ea) => XuLyAsync(channel, ea, ct);

        // autoAck = false: tự xác nhận thủ công sau khi đã ghi DB
        await channel.BasicConsumeAsync(
            RabbitTopology.AuditQueue, false, consumer, ct);

        logger.LogInformation(
            "Audit Worker đang lắng nghe queue {Queue}",
            RabbitTopology.AuditQueue);

        await Task.Delay(Timeout.Infinite, ct);
    }

    private async Task XuLyAsync(
        IChannel channel,
        BasicDeliverEventArgs ea,
        CancellationToken ct)
    {
        try
        {
            await GhiNhatKyAsync(ea, ct);
            await channel.BasicAckAsync(ea.DeliveryTag, false, ct);
        }
        catch (JsonException ex)
        {
            // Thông điệp hỏng: bỏ đi, đưa lại hàng đợi sẽ lặp vô hạn
            logger.LogError(
                ex,
                "Thông điệp {MessageId} không đọc được, bỏ qua",
                ea.BasicProperties.MessageId);

            await channel.BasicNackAsync(ea.DeliveryTag, false, false, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Lỗi tạm thời (ví dụ DB chưa sẵn sàng): đưa lại hàng đợi để xử lý sau
            logger.LogError(
                ex,
                "Chưa ghi được nhật ký cho thông điệp {MessageId}, đưa lại hàng đợi",
                ea.BasicProperties.MessageId);

            await Task.Delay(TimeSpan.FromSeconds(2), ct);
            await channel.BasicNackAsync(ea.DeliveryTag, false, true, ct);
        }
    }

    private async Task GhiNhatKyAsync(BasicDeliverEventArgs ea, CancellationToken ct)
    {
        switch (ea.RoutingKey)
        {
            case RabbitTopology.RoutingBidAccepted:
                {
                    var e = EventSerializer.Deserialize<BidAcceptedEvent>(ea.Body);

                    await GhiAsync(
                        e.EventId,
                        e.AuctionId,
                        e.BidderId,
                        nameof(BidAcceptedEvent),
                        $"{e.BidderName} trả giá {e.Amount:N0} VNĐ (lượt thứ {e.BidCount}, correlation {e.CorrelationId})",
                        e.BidTime,
                        ct);

                    break;
                }

            case RabbitTopology.RoutingAuctionClosed:
                {
                    var e = EventSerializer.Deserialize<AuctionClosedEvent>(ea.Body);

                    string noiDung = e.WinnerId is null
                        ? $"Phiên \"{e.ProductName}\" kết thúc, không có người thắng (không có lượt trả giá hợp lệ)"
                        : $"Phiên \"{e.ProductName}\" kết thúc, người thắng {e.WinnerName} với giá {e.FinalPrice:N0} VNĐ ({e.BidCount} lượt trả giá, correlation {e.CorrelationId})";

                    await GhiAsync(
                        e.EventId,
                        e.AuctionId,
                        e.WinnerId,
                        nameof(AuctionClosedEvent),
                        noiDung,
                        e.ClosedAt,
                        ct);

                    break;
                }

            default:
                logger.LogWarning(
                    "Chưa hỗ trợ sự kiện với routing key {RoutingKey}, bỏ qua",
                    ea.RoutingKey);
                break;
        }
    }

    private async Task GhiAsync(
        Guid eventId,
        Guid phienId,
        Guid? nguoiDungId,
        string loaiSuKien,
        string noiDung,
        DateTimeOffset thoiGian,
        CancellationToken ct)
    {
        // Id của dòng nhật ký chính là EventId; trùng thì bỏ qua (xử lý lặp an toàn)
        await using var lenh = dataSource.CreateCommand("""
            INSERT INTO nhat_ky_dau_gia
                ("Id", "PhienDauGiaId", "NguoiDungId", "LoaiSuKien", "NoiDung", "ThoiGian")
            VALUES
                (@id, @phien, @nguoi, @loai, @noiDung, @thoiGian)
            ON CONFLICT ("Id") DO NOTHING
            """);

        lenh.Parameters.AddWithValue("id", eventId);
        lenh.Parameters.AddWithValue("phien", phienId);
        lenh.Parameters.AddWithValue("nguoi", (object?)nguoiDungId ?? DBNull.Value);
        lenh.Parameters.AddWithValue("loai", loaiSuKien);
        lenh.Parameters.AddWithValue("noiDung", noiDung);
        lenh.Parameters.AddWithValue("thoiGian", thoiGian.ToUniversalTime());

        int soDong = await lenh.ExecuteNonQueryAsync(ct);

        if (soDong == 1)
        {
            logger.LogInformation(
                "Đã ghi nhật ký {LoaiSuKien} {EventId} của phiên {AuctionId}",
                loaiSuKien, eventId, phienId);
        }
        else
        {
            logger.LogInformation(
                "Sự kiện {EventId} đã được ghi trước đó, bỏ qua",
                eventId);
        }
    }
}