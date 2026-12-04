
namespace Auction.Api.Models;

// Thông tin tài khoản người dùng
public class NguoiDung
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string HoTen { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    // Không lưu mật khẩu dạng văn bản thông thường
    public string MatKhauHash { get; set; } = string.Empty;

    public string VaiTro { get; set; } = "User";

    public bool HoatDong { get; set; } = true;

    public DateTimeOffset NgayTao { get; set; }
        = DateTimeOffset.UtcNow;
}
