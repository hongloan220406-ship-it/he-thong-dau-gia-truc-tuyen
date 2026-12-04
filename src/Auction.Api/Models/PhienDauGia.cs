
using Auction.Api.Enums;

namespace Auction.Api.Models;

// Thông tin một phiên đấu giá
public class PhienDauGia
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid NguoiTaoId { get; set; }

    public string TenSanPham { get; set; } = string.Empty;

    public string MoTa { get; set; } = string.Empty;

    public string? HinhAnhUrl { get; set; }

    public decimal GiaKhoiDiem { get; set; }

    public decimal GiaHienTai { get; set; }

    public decimal BuocGiaToiThieu { get; set; }

    public int SoLuotTraGia { get; set; }

    public DateTimeOffset ThoiGianBatDau { get; set; }

    public DateTimeOffset ThoiGianKetThuc { get; set; }

    public TrangThaiDauGia TrangThai { get; set; }
        = TrangThaiDauGia.ChoBatDau;

    // Có thể chưa có người chiến thắng
    public Guid? NguoiThangId { get; set; }

    public DateTimeOffset NgayTao { get; set; }
        = DateTimeOffset.UtcNow;
}
