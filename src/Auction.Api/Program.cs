
using Auction.Api.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Auction.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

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

// Đăng ký OpenAPI trong môi trường Development
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Kiểm tra kết nối PostgreSQL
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

// Endpoint kiểm tra Auction API
app.MapGet("/", () =>
{
    return Results.Ok(new
    {
        tenDichVu = "Auction API",
        trangThai = "Dang hoat dong",
        phienBan = "1.0"
    });
});

// Đăng ký các API đấu giá
app.MapAuctionEndpoints();

// Khởi chạy ứng dụng
app.Run();