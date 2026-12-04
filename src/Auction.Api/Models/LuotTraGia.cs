
namespace Auction.Api.Models;

// Lưu thông tin từng lượt trả giá hợp lệ
public class LuotTraGia
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid PhienDauGiaId { get; set; }

    public Guid NguoiDungId { get; set; }

    // Mã yêu cầu dùng để chống ghi nhận trùng lặp
    public Guid MaYeuCau { get; set; }

    public decimal SoTien { get; set; }

    public DateTimeOffset ThoiGianTraGia { get; set; }
        = DateTimeOffset.UtcNow;
}
