
namespace Auction.Api.Models;

// Nhật ký các sự kiện của hệ thống đấu giá
public class NhatKyDauGia
{
    // ID này sẽ lấy từ EventId của RabbitMQ
    public Guid Id { get; set; }

    public Guid PhienDauGiaId { get; set; }

    public Guid? NguoiDungId { get; set; }

    public string LoaiSuKien { get; set; }
        = string.Empty;

    public string NoiDung { get; set; }
        = string.Empty;

    public DateTimeOffset ThoiGian { get; set; }
        = DateTimeOffset.UtcNow;
}
