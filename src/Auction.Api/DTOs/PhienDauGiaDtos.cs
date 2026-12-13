using Auction.Api.Enums;
using Auction.Api.Models;

namespace Auction.Api.DTOs;

// Dữ liệu client gửi lên khi tạo phiên đấu giá
public record TaoPhienDauGiaRequest(
    string TenSanPham,
    string? MoTa,
    string? HinhAnhUrl,
    decimal GiaKhoiDiem,
    decimal BuocGiaToiThieu,
    DateTimeOffset ThoiGianBatDau,
    DateTimeOffset ThoiGianKetThuc);

// Dữ liệu API trả về cho client
public record PhienDauGiaResponse(
    Guid Id,
    Guid NguoiTaoId,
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
    Guid? NguoiThangId,
    DateTimeOffset NgayTao);

public static class PhienDauGiaMapping
{
    // Chuyển entity trong DB thành dữ liệu trả về cho client
    public static PhienDauGiaResponse ToResponse(this PhienDauGia p) => new(
        p.Id,
        p.NguoiTaoId,
        p.TenSanPham,
        p.MoTa,
        p.HinhAnhUrl,
        p.GiaKhoiDiem,
        p.GiaHienTai,
        p.BuocGiaToiThieu,
        p.SoLuotTraGia,
        p.ThoiGianBatDau,
        p.ThoiGianKetThuc,
        p.TrangThai,
        p.NguoiThangId,
        p.NgayTao);
}