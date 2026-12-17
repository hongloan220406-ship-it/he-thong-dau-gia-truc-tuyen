using Auction.Contracts.Events;
using Auction.Contracts.Messaging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Auction.Api.Messaging;

public interface IEventPublisher
{
    Task PublishAsync<T>(
        string routingKey,
        T evt,
        CancellationToken ct = default)
        where T : IIntegrationEvent;
}

public sealed class RabbitMqEventPublisher(
    IOptions<RabbitMqOptions> options,
    ILogger<RabbitMqEventPublisher> logger)
    : IEventPublisher, IAsyncDisposable
{
    // Một kết nối và một channel dùng chung; khóa để các lần phát không đè nhau
    private readonly SemaphoreSlim _khoa = new(1, 1);
    private IConnection? _connection;
    private IChannel? _channel;

    public async Task PublishAsync<T>(
        string routingKey,
        T evt,
        CancellationToken ct = default)
        where T : IIntegrationEvent
    {
        var thuocTinh = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json",
            MessageId = evt.EventId.ToString(),
            CorrelationId = evt.CorrelationId.ToString(),
            Type = typeof(T).Name
        };

        var noiDung = EventSerializer.Serialize(evt);

        await _khoa.WaitAsync(ct);
        try
        {
            var channel = await LayKenhAsync(ct);

            await channel.BasicPublishAsync(
                exchange: RabbitTopology.Exchange,
                routingKey: routingKey,
                mandatory: true,
                basicProperties: thuocTinh,
                body: noiDung,
                cancellationToken: ct);
        }
        finally
        {
            _khoa.Release();
        }

        logger.LogInformation(
            "Đã phát {EventType} {EventId} (routing key {RoutingKey}, correlation {CorrelationId})",
            typeof(T).Name, evt.EventId, routingKey, evt.CorrelationId);
    }

    private async Task<IChannel> LayKenhAsync(CancellationToken ct)
    {
        if (_channel is { IsOpen: true })
        {
            return _channel;
        }

        await DongKetNoiAsync();

        _connection = await options.Value
            .TaoConnectionFactory()
            .CreateConnectionAsync("auction-api", ct);

        // Bật publisher confirms: phát xong chỉ khi RabbitMQ đã nhận
        _channel = await _connection.CreateChannelAsync(
            new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true),
            ct);

        await RabbitTopology.DeclareAsync(_channel, ct);

        logger.LogInformation(
            "Đã kết nối RabbitMQ tại {Host}:{Port}",
            options.Value.Host, options.Value.Port);

        return _channel;
    }

    private async Task DongKetNoiAsync()
    {
        try
        {
            if (_channel is not null)
            {
                await _channel.DisposeAsync();
            }

            if (_connection is not null)
            {
                await _connection.DisposeAsync();
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Lỗi khi đóng kết nối RabbitMQ cũ");
        }
        finally
        {
            _channel = null;
            _connection = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await DongKetNoiAsync();
        _khoa.Dispose();
    }
}