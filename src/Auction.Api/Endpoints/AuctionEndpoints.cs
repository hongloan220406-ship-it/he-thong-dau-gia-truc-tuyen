
using Auction.Api.Data;
using Auction.Api.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Auction.Api.Endpoints;

public static class AuctionEndpoints
{
    public static void MapAuctionEndpoints(
        this IEndpointRouteBuilder app)
    {
        // Nhóm các API liên quan đến đấu giá
        var group = app.MapGroup("/auctions")
            .WithTags("Auctions");

        // GET /auctions
        group.MapGet("", LayDanhSachPhienDauGia)
            .WithName("LayDanhSachPhienDauGia");
    }

    // Lấy danh sách phiên đấu giá
    private static async Task<IResult>
        LayDanhSachPhienDauGia(
            AuctionDbContext dbContext,
            CancellationToken cancellationToken)
    {
        var danhSach = await dbContext.PhienDauGias
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .Select(x => new PhienDauGiaResponse(
                x.Id,
                x.TenSanPham,
                x.MoTa,
                x.HinhAnhUrl,
                x.GiaKhoiDiem,
                x.GiaHienTai,
                x.BuocGiaToiThieu,
                x.SoLuotTraGia,
                x.ThoiGianBatDau,
                x.ThoiGianKetThuc,
                x.TrangThai,
                x.NguoiThangId
            ))
            .ToListAsync(cancellationToken);

        return Results.Ok(danhSach);
    }
}
