using RabbitMQ.Client;

namespace Auction.Contracts.Messaging;

// Cấu hình kết nối RabbitMQ, đọc từ mục "RabbitMq" trong cấu hình
public class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string Host { get; set; } = "localhost";

    public int Port { get; set; } = 5672;

    public string User { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public ConnectionFactory TaoConnectionFactory() => new()
    {
        HostName = Host,
        Port = Port,
        UserName = User,
        Password = Password
    };
}