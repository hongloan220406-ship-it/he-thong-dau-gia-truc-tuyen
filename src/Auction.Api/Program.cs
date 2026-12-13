using System.Text.Json.Serialization;
using Auction.Api.Data;
using Auction.Api.Endpoints;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Trả enum dạng chữ ("DangDienRa") thay vì số (1)
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// Đăng ký OpenAPI
builder.Services.AddOpenApi();

// Đọc cấu hình PostgreSQL
var connectionString = builder.Configuration
    .GetConnectionString("DauGia")
    ?? throw new InvalidOperationException(
        "Chưa cấu hình kết nối PostgreSQL.");

// Đọc mật khẩu từ User Secrets
var password = builder.Configuration["PostgreSQL:Password"]
    ?? throw new InvalidOperationException(
        "Chưa cấu hình mật khẩu PostgreSQL.");

// Xây dựng chuỗi kết nối an toàn
var connectionBuilder =
    new NpgsqlConnectionStringBuilder(connectionString);

connectionBuilder.Password = password;

// Đăng ký Entity Framework Core
builder.Services.AddDbContext<AuctionDbContext>(options =>
{
    options.UseNpgsql(connectionBuilder.ConnectionString);
});

var app = builder.Build();

// Các thao tác dành cho môi trường phát triển
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Tự áp dụng migration và nạp người dùng mẫu
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AuctionDbContext>();
        await db.Database.MigrateAsync();
        await DuLieuMau.NapNguoiDungMauAsync(db);
    }

    // Kiểm tra kết nối cơ sở dữ liệu
    app.MapGet("/health/database",
        async (AuctionDbContext dbContext) =>
        {
            bool ketNoi = await dbContext.Database
                .CanConnectAsync();

            if (ketNoi)
            {
                return Results.Ok(new
                {
                    thanhCong = true,
                    thongBao = "Ket noi PostgreSQL thanh cong"
                });
            }

            return Results.Problem(
                detail: "Khong the ket noi PostgreSQL",
                statusCode: 503);
        });
}

// Các endpoint nghiệp vụ
app.MapAuctionEndpoints();

app.Run();