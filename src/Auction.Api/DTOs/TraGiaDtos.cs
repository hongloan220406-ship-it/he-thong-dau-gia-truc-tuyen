namespace Auction.Api.DTOs;

// Client gửi lên khi trả giá.
// MaYeuCau do client sinh (GUID), mỗi lần bấm "Gửi giá" một mã; gửi lại cùng mã thì không bị ghi trùng (BR-06).
public record TraGiaRequest(decimal SoTien, Guid MaYeuCau);

// Kết quả sau khi trả giá thành công
public record KetQuaTraGiaResponse(
    Guid LuotTraGiaId,
    Guid PhienDauGiaId,
    decimal SoTien,
    decimal GiaHienTai,
    int SoLuotTraGia,
    DateTimeOffset ThoiGianTraGia);

// Một dòng trong lịch sử trả giá
public record LuotTraGiaResponse(
    Guid Id,
    Guid PhienDauGiaId,
    Guid NguoiDungId,
    string TenNguoiTraGia,
    decimal SoTien,
    DateTimeOffset ThoiGianTraGia);