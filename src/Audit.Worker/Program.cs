using Audit.Worker;
using Auction.Contracts.Messaging;
using Npgsql;

var builder = Host.CreateApplicationBuilder(args);

// Cấu hình RabbitMQ
builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));

// Cấu hình PostgreSQL (mật khẩu lấy từ User Secrets hoặc biến môi trường)
var connectionString = builder.Configuration
    .GetConnectionString("DauGia")
    ?? throw new InvalidOperationException(
        "Chưa cấu hình kết nối PostgreSQL.");

var password = builder.Configuration["PostgreSQL:Password"]
    ?? throw new InvalidOperationException(
        "Chưa cấu hình mật khẩu PostgreSQL.");

var connectionBuilder = new NpgsqlConnectionStringBuilder(connectionString)
{
    Password = password
};

builder.Services.AddSingleton(
    _ => NpgsqlDataSource.Create(connectionBuilder.ConnectionString));

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();