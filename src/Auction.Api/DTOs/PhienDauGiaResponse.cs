
using Auction.Api.Enums;

namespace Auction.Api.DTOs;

public record PhienDauGiaResponse(
    Guid Id,
    string TenSanPham,
    string MoTa,
    string? HinhAnhUrl,
    decimal GiaKhoiDiem,
    decimal GiaHienTai,
    decimal BuocGiaToiThieu,
    int SoLuotTraGia,
    DateTimeOffset ThoiGianBatDau,
    DateTimeOffset ThoiGianKetThuc,
    TrangThaiDauGia TrangThai,
    Guid? NguoiThangId
);
