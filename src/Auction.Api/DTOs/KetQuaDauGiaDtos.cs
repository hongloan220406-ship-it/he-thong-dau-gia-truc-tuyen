using Auction.Api.Enums;

namespace Auction.Api.DTOs;

// Kết quả của một phiên đã kết thúc
public record KetQuaDauGiaResponse(
    Guid PhienDauGiaId,
    string TenSanPham,
    TrangThaiDauGia TrangThai,
    bool CoNguoiThang,
    Guid? NguoiThangId,
    string? TenNguoiThang,
    decimal GiaCuoiCung,
    int SoLuotTraGia,
    DateTimeOffset ThoiGianKetThuc);