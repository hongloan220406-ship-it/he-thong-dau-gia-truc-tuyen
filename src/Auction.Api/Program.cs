
using Auction.Api.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Đăng ký Controller
builder.Services.AddControllers();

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

// Các endpoint dành cho môi trường phát triển
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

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

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
