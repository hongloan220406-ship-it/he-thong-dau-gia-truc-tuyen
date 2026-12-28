using Auction.Api.Data;
using Auction.Api.Enums;
using Auction.Api.Messaging;
using Auction.Contracts.Events;
using Auction.Contracts.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Auction.Api.Services;

// Tác vụ nền: mỗi giây mở các phiên đến giờ bắt đầu và đóng các phiên hết giờ
public class AuctionLifecycleService(
    IServiceScopeFactory scopeFactory,
    IEventPublisher publisher,
    TimeProvider timeProvider,
    ILogger<AuctionLifecycleService> logger) : BackgroundService
{
    // Sự kiện đã chốt trong DB nhưng chưa phát được (ví dụ RabbitMQ đang tắt)
    private readonly Queue<AuctionClosedEvent> _chuaPhat = new();
    private DateTimeOffset _thuLaiLucNao = DateTimeOffset.MinValue;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var dongHo = new PeriodicTimer(TimeSpan.FromSeconds(1));

        try
        {
            while (await dongHo.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await PhatLaiSuKienChuaPhatAsync(stoppingToken);
                    await XuLyMotLuotAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Lỗi khi kiểm tra vòng đời các phiên đấu giá");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Ứng dụng đang tắt
        }
    }

    private async Task XuLyMotLuotAsync(CancellationToken ct)
    {
        var bayGio = timeProvider.GetUtcNow();

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuctionDbContext>();

        // 1. Mở các phiên đã đến giờ bắt đầu (một câu UPDATE duy nhất)
        int soPhienMo = await db.PhienDauGias
            .Where(x => x.TrangThai == TrangThaiDauGia.ChoBatDau
                        && x.ThoiGianBatDau <= bayGio
                        && x.ThoiGianKetThuc > bayGio)
            .ExecuteUpdateAsync(
                s => s.SetProperty(x => x.TrangThai, TrangThaiDauGia.DangDienRa),
                ct);

        if (soPhienMo > 0)
        {
            logger.LogInformation(
                "Đã mở {SoPhien} phiên đấu giá đến giờ bắt đầu", soPhienMo);
        }

        // 2. Tìm các phiên đã hết giờ nhưng chưa đóng
        var canDong = await db.PhienDauGias
            .AsNoTracking()
            .Where(x => (x.TrangThai == TrangThaiDauGia.ChoBatDau
                         || x.TrangThai == TrangThaiDauGia.DangDienRa)
                        && x.ThoiGianKetThuc <= bayGio)
            .Select(x => x.Id)
            .ToListAsync(ct);

        foreach (var id in canDong)
        {
            await DongPhienAsync(id, ct);
        }
    }

    private async Task DongPhienAsync(Guid id, CancellationToken ct)
    {
        // Mỗi phiên dùng một scope riêng (DbContext mới, không giữ dữ liệu cũ)
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuctionDbContext>();

        AuctionClosedEvent evt;

        await using (var giaoDich = await db.Database.BeginTransactionAsync(ct))
        {
            // Khóa dòng giống như khi trả giá: lượt trả giá và việc đóng phiên không đè nhau
            await db.Database.ExecuteSqlAsync(
                $"""SELECT 1 FROM phien_dau_gia WHERE "Id" = {id} FOR UPDATE""",
                ct);

            var phien = await db.PhienDauGias
                .FirstOrDefaultAsync(x => x.Id == id, ct);

            var bayGio = timeProvider.GetUtcNow();

            // Kiểm tra lại sau khi giữ khóa: có thể nơi khác đã đóng rồi
            if (phien is null
                || phien.TrangThai is not (TrangThaiDauGia.ChoBatDau or TrangThaiDauGia.DangDienRa)
                || phien.ThoiGianKetThuc > bayGio)
            {
                return;
            }

            // BR-09: người có lượt trả giá hợp lệ cao nhất là người thắng
            var thang = await (
                from l in db.LuotTraGias.AsNoTracking()
                join n in db.NguoiDungs.AsNoTracking() on l.NguoiDungId equals n.Id
                where l.PhienDauGiaId == id
                orderby l.SoTien descending, l.ThoiGianTraGia
                select new { l.NguoiDungId, n.HoTen, l.SoTien })
                .FirstOrDefaultAsync(ct);

            phien.TrangThai = TrangThaiDauGia.DaKetThuc;

            // BR-10: không có lượt trả giá hợp lệ thì không có người thắng
            if (thang is not null)
            {
                phien.NguoiThangId = thang.NguoiDungId;
                phien.GiaHienTai = thang.SoTien;
            }

            await db.SaveChangesAsync(ct);
            await giaoDich.CommitAsync(ct);

            if (thang is null)
            {
                logger.LogInformation(
                    "Đã đóng phiên {AuctionId}: không có người thắng", id);
            }
            else
            {
                logger.LogInformation(
                    "Đã đóng phiên {AuctionId}: người thắng {WinnerName}, giá {Price}",
                    id, thang.HoTen, thang.SoTien);
            }

            evt = new AuctionClosedEvent(
                EventId: Guid.NewGuid(),
                CorrelationId: Guid.NewGuid(),
                OccurredAt: bayGio,
                AuctionId: phien.Id,
                ProductName: phien.TenSanPham,
                WinnerId: thang?.NguoiDungId,
                WinnerName: thang?.HoTen,
                FinalPrice: phien.GiaHienTai,
                BidCount: phien.SoLuotTraGia,
                ClosedAt: bayGio);
        }

        // Phát sự kiện SAU khi đã commit
        await PhatAsync(evt, ct);
    }

    private async Task<bool> PhatAsync(AuctionClosedEvent evt, CancellationToken ct)
    {
        try
        {
            await publisher.PublishAsync(
                RabbitTopology.RoutingAuctionClosed, evt, ct);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(
                ex,
                "Chưa phát được AuctionClosed của phiên {AuctionId}, thử lại sau 10 giây",
                evt.AuctionId);

            _chuaPhat.Enqueue(evt);
            _thuLaiLucNao = timeProvider.GetUtcNow().AddSeconds(10);
            return false;
        }
    }

    private async Task PhatLaiSuKienChuaPhatAsync(CancellationToken ct)
    {
        if (_chuaPhat.Count == 0 || timeProvider.GetUtcNow() < _thuLaiLucNao)
        {
            return;
        }

        while (_chuaPhat.TryDequeue(out var evt))
        {
            // Nếu vẫn lỗi, PhatAsync tự xếp lại hàng đợi, ta dừng để thử ở lần sau
            if (!await PhatAsync(evt, ct))
            {
                break;
            }
        }
    }
}