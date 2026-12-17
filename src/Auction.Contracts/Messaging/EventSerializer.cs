using System.Text.Json;

namespace Auction.Contracts.Messaging;

// Chuyển sự kiện qua lại giữa object và JSON (UTF-8)
public static class EventSerializer
{
    private static readonly JsonSerializerOptions Options =
        new(JsonSerializerDefaults.Web);

    public static byte[] Serialize<T>(T value) =>
        JsonSerializer.SerializeToUtf8Bytes(value, Options);

    public static T Deserialize<T>(ReadOnlyMemory<byte> body) =>
        JsonSerializer.Deserialize<T>(body.Span, Options)
        ?? throw new JsonException(
            $"Thông điệp rỗng, không đọc được {typeof(T).Name}.");
}