using Auction.Api.Data;
using Auction.Api.DTOs;
using Auction.Api.Enums;
using Auction.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Auction.Api.Endpoints;

public static class AuctionEndpoints
{
    // Cột trong DB là numeric(18,0) nên cần chặn giá quá lớn
    internal const decimal GiaToiDa = 1_000_000_000_000m;

    public static IEndpointRouteBuilder MapAuctionEndpoints(
        this IEndpointRouteBuilder app)
    {
        var nhom = app.MapGroup("/auctions").WithTags("Auctions");

        nhom.MapPost("/", TaoPhien);
        nhom.MapGet("/", LayDanhSach);
        nhom.MapGet("/{id:guid}", LayChiTiet);
        nhom.MapGet("/{id:guid}/result", LayKetQua);
        return app;
    }

    // POST /auctions
    private static async Task<IResult> TaoPhien(
        TaoPhienDauGiaRequest request,
        [FromHeader(Name = "X-User-Id")] Guid? nguoiDungId,
        AuctionDbContext db,
        ILogger<Program> logger,
        CancellationToken ct)
    {
        // Tạm thời giả lập đăng nhập bằng header X-User-Id
        if (nguoiDungId is null)
        {
            return Results.Problem(
                title: "Chưa đăng nhập",
                detail: "Thiếu header X-User-Id.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        bool nguoiDungHopLe = await db.NguoiDungs.AnyAsync(
            x => x.Id == nguoiDungId.Value && x.HoatDong, ct);

        if (!nguoiDungHopLe)
        {
            return Results.Problem(
                title: "Chưa đăng nhập",
                detail: "Người dùng không tồn tại hoặc đã bị khóa.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var bayGio = DateTimeOffset.UtcNow;

        var loi = KiemTraDuLieu(request, bayGio);
        if (loi.Count > 0)
        {
            return Results.ValidationProblem(loi);
        }

        // Npgsql chỉ lưu được thời gian ở dạng UTC
        var batDau = request.ThoiGianBatDau.ToUniversalTime();
        var ketThuc = request.ThoiGianKetThuc.ToUniversalTime();

        var phien = new PhienDauGia
        {
            NguoiTaoId = nguoiDungId.Value,
            TenSanPham = request.TenSanPham.Trim(),
            MoTa = request.MoTa?.Trim() ?? string.Empty,
            HinhAnhUrl = request.HinhAnhUrl,
            GiaKhoiDiem = request.GiaKhoiDiem,
            GiaHienTai = request.GiaKhoiDiem,
            BuocGiaToiThieu = request.BuocGiaToiThieu,
            ThoiGianBatDau = batDau,
            ThoiGianKetThuc = ketThuc,
            TrangThai = batDau <= bayGio
                ? TrangThaiDauGia.DangDienRa
                : TrangThaiDauGia.ChoBatDau
        };

        db.PhienDauGias.Add(phien);
        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Đã tạo phiên đấu giá {AuctionId} bởi người dùng {UserId}",
            phien.Id, nguoiDungId);

        return Results.Created($"/auctions/{phien.Id}", phien.ToResponse());
    }

    // GET /auctions hoặc GET /auctions?trangThai=DangDienRa
    private static async Task<IResult> LayDanhSach(
        TrangThaiDauGia? trangThai,
        AuctionDbContext db,
        CancellationToken ct)
    {
        IQueryable<PhienDauGia> truyVan = db.PhienDauGias.AsNoTracking();

        if (trangThai is not null)
        {
            truyVan = truyVan.Where(x => x.TrangThai == trangThai.Value);
        }

        var danhSach = await truyVan
            .OrderByDescending(x => x.NgayTao)
            .ToListAsync(ct);

        return Results.Ok(danhSach.Select(x => x.ToResponse()));
    }

    // GET /auctions/{id}
    private static async Task<IResult> LayChiTiet(
        Guid id,
        AuctionDbContext db,
        CancellationToken ct)
    {
        var phien = await db.PhienDauGias
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (phien is null)
        {
            return Results.NotFound(new
            {
                thongBao = "Không tìm thấy phiên đấu giá."
            });
        }

        return Results.Ok(phien.ToResponse());
    }

    // GET /auctions/{id}/result
    private static async Task<IResult> LayKetQua(
        Guid id,
        AuctionDbContext db,
        CancellationToken ct)
    {
        var phien = await db.PhienDauGias
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (phien is null)
        {
            return Results.NotFound(new
            {
                thongBao = "Không tìm thấy phiên đấu giá."
            });
        }

        if (phien.TrangThai != TrangThaiDauGia.DaKetThuc)
        {
            return Results.Problem(
                title: "Phiên chưa kết thúc",
                detail: "Kết quả chỉ có sau khi phiên kết thúc.",
                statusCode: StatusCodes.Status409Conflict);
        }

        string? tenNguoiThang = null;

        if (phien.NguoiThangId is Guid nguoiThangId)
        {
            tenNguoiThang = await db.NguoiDungs
                .AsNoTracking()
                .Where(x => x.Id == nguoiThangId)
                .Select(x => x.HoTen)
                .FirstOrDefaultAsync(ct);
        }

        return Results.Ok(new KetQuaDauGiaResponse(
            phien.Id,
            phien.TenSanPham,
            phien.TrangThai,
            phien.NguoiThangId is not null,
            phien.NguoiThangId,
            tenNguoiThang,
            phien.GiaHienTai,
            phien.SoLuotTraGia,
            phien.ThoiGianKetThuc));
    }

    // Kiểm tra dữ liệu đầu vào, trả về danh sách lỗi theo từng trường
    private static Dictionary<string, string[]> KiemTraDuLieu(
        TaoPhienDauGiaRequest r,
        DateTimeOffset bayGio)
    {
        var loi = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(r.TenSanPham))
        {
            loi["tenSanPham"] = ["Tên sản phẩm không được để trống."];
        }
        else if (r.TenSanPham.Trim().Length > 200)
        {
            loi["tenSanPham"] = ["Tên sản phẩm tối đa 200 ký tự."];
        }

        if (r.MoTa is { Length: > 2000 })
        {
            loi["moTa"] = ["Mô tả tối đa 2000 ký tự."];
        }

        if (r.HinhAnhUrl is { Length: > 1000 })
        {
            loi["hinhAnhUrl"] = ["Đường dẫn ảnh tối đa 1000 ký tự."];
        }

        if (r.GiaKhoiDiem <= 0
            || r.GiaKhoiDiem > GiaToiDa
            || r.GiaKhoiDiem != decimal.Truncate(r.GiaKhoiDiem))
        {
            loi["giaKhoiDiem"] =
            [
                $"Giá khởi điểm phải là số nguyên VNĐ, lớn hơn 0 và không vượt quá {GiaToiDa:N0}."
            ];
        }

        if (r.BuocGiaToiThieu <= 0
            || r.BuocGiaToiThieu > GiaToiDa
            || r.BuocGiaToiThieu != decimal.Truncate(r.BuocGiaToiThieu))
        {
            loi["buocGiaToiThieu"] =
            [
                $"Bước giá phải là số nguyên VNĐ, lớn hơn 0 và không vượt quá {GiaToiDa:N0}."
            ];
        }

        if (r.ThoiGianBatDau == default)
        {
            loi["thoiGianBatDau"] = ["Thiếu thời gian bắt đầu."];
        }

        if (r.ThoiGianKetThuc <= r.ThoiGianBatDau)
        {
            loi["thoiGianKetThuc"] =
                ["Thời gian kết thúc phải sau thời gian bắt đầu."];
        }
        else if (r.ThoiGianKetThuc <= bayGio)
        {
            loi["thoiGianKetThuc"] =
                ["Thời gian kết thúc phải ở tương lai."];
        }

        return loi;
    }
}