using Auction.Api.Data;
using Auction.Api.DTOs;
using Auction.Api.Enums;
using Auction.Api.Models;
using Auction.Contracts.Bidding;
using Grpc.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Auction.Api.Messaging;
using Auction.Contracts.Events;
using Auction.Contracts.Messaging;

namespace Auction.Api.Endpoints;

public static class BidEndpoints
{
    public static IEndpointRouteBuilder MapBidEndpoints(
        this IEndpointRouteBuilder app)
    {
        var nhom = app.MapGroup("/auctions/{id:guid}/bids").WithTags("Bids");

        nhom.MapPost("/", TraGia);
        nhom.MapGet("/", LayLichSu);

        return app;
    }

    // POST /auctions/{id}/bids
    private static async Task<IResult> TraGia(
        Guid id,
        TraGiaRequest request,
        [FromHeader(Name = "X-User-Id")] Guid? nguoiDungId,
        AuctionDbContext db,
        BidValidator.BidValidatorClient validator,
        IEventPublisher publisher,
        TimeProvider timeProvider,
        ILogger<Program> logger,
        CancellationToken ct)
    {
        // BR-01 (tạm thời): giả lập đăng nhập bằng header X-User-Id
        if (nguoiDungId is null)
        {
            return Results.Problem(
                title: "Chưa đăng nhập",
                detail: "Thiếu header X-User-Id.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var nguoiTraGiaId = nguoiDungId.Value;

        var loi = KiemTraDauVao(request);
        if (loi.Count > 0)
        {
            return Results.ValidationProblem(loi);
        }

        var tenNguoiTraGia = await db.NguoiDungs
            .AsNoTracking()
            .Where(x => x.Id == nguoiTraGiaId && x.HoatDong)
            .Select(x => x.HoTen)
            .FirstOrDefaultAsync(ct);

        if (tenNguoiTraGia is null)
        {
            return Results.Problem(
                title: "Chưa đăng nhập",
                detail: "Người dùng không tồn tại hoặc đã bị khóa.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        // BR-07: mở transaction và khóa dòng của phiên đấu giá.
        // Các lượt trả giá cùng phiên sẽ xếp hàng xử lý lần lượt.
        await using var giaoDich = await db.Database.BeginTransactionAsync(ct);

        await db.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM phien_dau_gia WHERE "Id" = {id} FOR UPDATE""",
            ct);

        // Đọc trạng thái MỚI NHẤT sau khi đã giữ khóa
        var phien = await db.PhienDauGias
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (phien is null)
        {
            return Results.NotFound(new
            {
                thongBao = "Không tìm thấy phiên đấu giá."
            });
        }

        // BR-06: yêu cầu đã được ghi nhận trước đó thì trả lại kết quả cũ
        var daGhiNhan = await db.LuotTraGias
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.PhienDauGiaId == id
                && x.NguoiDungId == nguoiTraGiaId
                && x.MaYeuCau == request.MaYeuCau, ct);

        if (daGhiNhan is not null)
        {
            logger.LogInformation(
                "Yêu cầu trả giá {MaYeuCau} đã được ghi nhận trước đó, trả lại kết quả cũ",
                request.MaYeuCau);

            return Results.Ok(TaoKetQua(daGhiNhan, phien));
        }

        // Gửi ảnh chụp trạng thái phiên sang Bid Validation Service
        var yeuCauGrpc = new ValidateBidRequest
        {
            AuctionId = phien.Id.ToString(),
            BidderId = nguoiTraGiaId.ToString(),
            CreatorId = phien.NguoiTaoId.ToString(),
            Amount = (long)request.SoTien,
            StartingPrice = (long)phien.GiaKhoiDiem,
            CurrentPrice = (long)phien.GiaHienTai,
            MinIncrement = (long)phien.BuocGiaToiThieu,
            BidCount = phien.SoLuotTraGia,
            Status = ChuyenTrangThai(phien.TrangThai),
            StartTimeUnixMs = phien.ThoiGianBatDau.ToUnixTimeMilliseconds(),
            EndTimeUnixMs = phien.ThoiGianKetThuc.ToUnixTimeMilliseconds()
        };

        ValidateBidReply ketQua;

        try
        {
            ketQua = await validator.ValidateBidAsync(
                yeuCauGrpc,
                deadline: DateTime.UtcNow.AddSeconds(3),
                cancellationToken: ct);
        }
        catch (RpcException ex)
        {
            logger.LogError(
                ex,
                "Không gọi được BidValidation.Service (mã gRPC: {StatusCode})",
                ex.StatusCode);

            return Results.Problem(
                title: "Dịch vụ kiểm tra giá tạm thời không khả dụng",
                detail: "Vui lòng thử lại sau ít phút.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        if (!ketQua.IsValid)
        {
            logger.LogInformation(
                "Từ chối lượt trả giá: phiên {AuctionId}, người dùng {UserId}, lý do {Reason}",
                id, nguoiTraGiaId, ketQua.Reason);

            return Results.Problem(
                title: "Lượt trả giá bị từ chối",
                detail: ketQua.Message,
                statusCode: MaTrangThaiHttp(ketQua.Reason),
                extensions: new Dictionary<string, object?>
                {
                    ["reason"] = ketQua.Reason.ToString(),
                    ["minAcceptableAmount"] = ketQua.MinAcceptableAmount
                });
        }

        // Hợp lệ: lưu lượt trả giá và cập nhật giá hiện tại trong cùng một transaction
        var luot = new LuotTraGia
        {
            PhienDauGiaId = phien.Id,
            NguoiDungId = nguoiTraGiaId,
            MaYeuCau = request.MaYeuCau,
            SoTien = request.SoTien,
            ThoiGianTraGia = timeProvider.GetUtcNow()
        };

        db.LuotTraGias.Add(luot);

        phien.GiaHienTai = request.SoTien;
        phien.SoLuotTraGia += 1;

        await db.SaveChangesAsync(ct);
        await giaoDich.CommitAsync(ct);

        logger.LogInformation(
            "Đã ghi nhận lượt trả giá {BidId}: phiên {AuctionId}, người dùng {UserId}, số tiền {Amount}",
            luot.Id, phien.Id, nguoiTraGiaId, luot.SoTien);

        // Phát sự kiện SAU khi commit thành công.
        // Lỗi RabbitMQ không được làm hỏng lượt trả giá đã ghi nhận.
        try
        {
            await publisher.PublishAsync(
                RabbitTopology.RoutingBidAccepted,
                new BidAcceptedEvent(
                    EventId: Guid.NewGuid(),
                    CorrelationId: Guid.NewGuid(),
                    OccurredAt: timeProvider.GetUtcNow(),
                    AuctionId: phien.Id,
                    BidId: luot.Id,
                    BidderId: nguoiTraGiaId,
                    BidderName: tenNguoiTraGia,
                    Amount: luot.SoTien,
                    CurrentPrice: phien.GiaHienTai,
                    BidCount: phien.SoLuotTraGia,
                    BidTime: luot.ThoiGianTraGia),
                ct);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Không phát được sự kiện BidAccepted cho lượt trả giá {BidId}",
                luot.Id);
        }

        return Results.Created($"/auctions/{id}/bids", TaoKetQua(luot, phien));
    }

    // GET /auctions/{id}/bids
    private static async Task<IResult> LayLichSu(
        Guid id,
        AuctionDbContext db,
        CancellationToken ct)
    {
        bool tonTai = await db.PhienDauGias.AnyAsync(x => x.Id == id, ct);

        if (!tonTai)
        {
            return Results.NotFound(new
            {
                thongBao = "Không tìm thấy phiên đấu giá."
            });
        }

        var danhSach = await (
            from l in db.LuotTraGias.AsNoTracking()
            join n in db.NguoiDungs.AsNoTracking() on l.NguoiDungId equals n.Id
            where l.PhienDauGiaId == id
            orderby l.ThoiGianTraGia descending
            select new LuotTraGiaResponse(
                l.Id,
                l.PhienDauGiaId,
                l.NguoiDungId,
                n.HoTen,
                l.SoTien,
                l.ThoiGianTraGia))
            .ToListAsync(ct);

        return Results.Ok(danhSach);
    }

    private static KetQuaTraGiaResponse TaoKetQua(
        LuotTraGia luot,
        PhienDauGia phien) => new(
            luot.Id,
            luot.PhienDauGiaId,
            luot.SoTien,
            phien.GiaHienTai,
            phien.SoLuotTraGia,
            luot.ThoiGianTraGia);

    private static AuctionStatus ChuyenTrangThai(TrangThaiDauGia trangThai)
        => trangThai switch
        {
            TrangThaiDauGia.ChoBatDau => AuctionStatus.Pending,
            TrangThaiDauGia.DangDienRa => AuctionStatus.Active,
            TrangThaiDauGia.DaKetThuc => AuctionStatus.Ended,
            TrangThaiDauGia.DaHuy => AuctionStatus.Cancelled,
            _ => AuctionStatus.Unspecified
        };

    private static int MaTrangThaiHttp(BidRejectReason lyDo) => lyDo switch
    {
        BidRejectReason.InvalidRequest => StatusCodes.Status400BadRequest,
        BidRejectReason.SelfBidding => StatusCodes.Status403Forbidden,
        BidRejectReason.AuctionNotActive => StatusCodes.Status409Conflict,
        BidRejectReason.AuctionEnded => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status422UnprocessableEntity
    };

    private static Dictionary<string, string[]> KiemTraDauVao(TraGiaRequest r)
    {
        var loi = new Dictionary<string, string[]>();

        if (r.SoTien <= 0
            || r.SoTien > AuctionEndpoints.GiaToiDa
            || r.SoTien != decimal.Truncate(r.SoTien))
        {
            loi["soTien"] =
            [
                $"Số tiền phải là số nguyên VNĐ, lớn hơn 0 và không vượt quá {AuctionEndpoints.GiaToiDa:N0}."
            ];
        }

        if (r.MaYeuCau == Guid.Empty)
        {
            loi["maYeuCau"] =
            [
                "Thiếu mã yêu cầu (maYeuCau). Client cần sinh một GUID cho mỗi lần gửi giá."
            ];
        }

        return loi;
    }
}