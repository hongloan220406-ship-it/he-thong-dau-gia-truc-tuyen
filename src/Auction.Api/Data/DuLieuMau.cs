using Auction.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Auction.Api.Data;

// Dữ liệu mẫu chỉ dùng khi phát triển (chưa có chức năng đăng ký)
public static class DuLieuMau
{
    public static readonly Guid NguoiBanId =
        Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static readonly Guid NguoiMua1Id =
        Guid.Parse("22222222-2222-2222-2222-222222222222");

    public static readonly Guid NguoiMua2Id =
        Guid.Parse("33333333-3333-3333-3333-333333333333");

    public static async Task NapNguoiDungMauAsync(AuctionDbContext db)
    {
        // Đã có người dùng thì không nạp lại
        if (await db.NguoiDungs.AnyAsync())
        {
            return;
        }

        db.NguoiDungs.AddRange(
            new NguoiDung
            {
                Id = NguoiBanId,
                HoTen = "Nguyễn Văn Bán",
                Email = "ban@example.com",
                MatKhauHash = "chua-dung-den"
            },
            new NguoiDung
            {
                Id = NguoiMua1Id,
                HoTen = "Trần Thị Mua Một",
                Email = "mua1@example.com",
                MatKhauHash = "chua-dung-den"
            },
            new NguoiDung
            {
                Id = NguoiMua2Id,
                HoTen = "Lê Văn Mua Hai",
                Email = "mua2@example.com",
                MatKhauHash = "chua-dung-den"
            });

        await db.SaveChangesAsync();
    }
}