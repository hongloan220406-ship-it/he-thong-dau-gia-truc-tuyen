using Auction.Contracts.Bidding;
using BidValidation.Service.Rules;

namespace Auction.Tests;

public class BidRulesTests
{
    private static readonly DateTimeOffset BayGio =
        new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);

    private static readonly Guid NguoiTao = Guid.NewGuid();
    private static readonly Guid NguoiMua = Guid.NewGuid();

    // Tạo yêu cầu hợp lệ mặc định, mỗi test chỉ đổi đúng thứ cần thử
    private static ValidateBidRequest TaoYeuCau(
        long soTien = 5_000_000,
        int soLuotDaCo = 0,
        long giaHienTai = 5_000_000,
        AuctionStatus trangThai = AuctionStatus.Active,
        Guid? nguoiTra = null,
        DateTimeOffset? batDau = null,
        DateTimeOffset? ketThuc = null) => new()
        {
            AuctionId = Guid.NewGuid().ToString(),
            BidderId = (nguoiTra ?? NguoiMua).ToString(),
            CreatorId = NguoiTao.ToString(),
            Amount = soTien,
            StartingPrice = 5_000_000,
            CurrentPrice = giaHienTai,
            MinIncrement = 100_000,
            BidCount = soLuotDaCo,
            Status = trangThai,
            StartTimeUnixMs = (batDau ?? BayGio.AddHours(-1)).ToUnixTimeMilliseconds(),
            EndTimeUnixMs = (ketThuc ?? BayGio.AddHours(1)).ToUnixTimeMilliseconds()
        };

    [Fact]
    public void HopLe_LuotDauBangDungGiaKhoiDiem()
    {
        var kq = BidRules.Check(TaoYeuCau(soTien: 5_000_000), BayGio);

        Assert.True(kq.IsValid);
        Assert.Equal(BidRejectReason.None, kq.Reason);
    }

    [Fact]
    public void TuChoi_GiaThapHonGiaKhoiDiem()
    {
        var kq = BidRules.Check(TaoYeuCau(soTien: 4_999_999), BayGio);

        Assert.False(kq.IsValid);
        Assert.Equal(BidRejectReason.BelowStartingPrice, kq.Reason);
        Assert.Equal(5_000_000, kq.MinAcceptableAmount);
    }

    [Fact]
    public void TuChoi_NguoiTaoTuTraGia()
    {
        var kq = BidRules.Check(TaoYeuCau(nguoiTra: NguoiTao), BayGio);

        Assert.False(kq.IsValid);
        Assert.Equal(BidRejectReason.SelfBidding, kq.Reason);
    }

    [Theory]
    [InlineData(AuctionStatus.Pending)]
    [InlineData(AuctionStatus.Cancelled)]
    [InlineData(AuctionStatus.Unspecified)]
    public void TuChoi_PhienKhongOTrangThaiHoatDong(AuctionStatus trangThai)
    {
        var kq = BidRules.Check(TaoYeuCau(trangThai: trangThai), BayGio);

        Assert.False(kq.IsValid);
        Assert.Equal(BidRejectReason.AuctionNotActive, kq.Reason);
    }

    [Fact]
    public void TuChoi_PhienDaKetThucTheoTrangThai()
    {
        var kq = BidRules.Check(
            TaoYeuCau(trangThai: AuctionStatus.Ended), BayGio);

        Assert.False(kq.IsValid);
        Assert.Equal(BidRejectReason.AuctionEnded, kq.Reason);
    }

    [Theory]
    [InlineData(0)]    // đúng thời điểm kết thúc cũng bị từ chối
    [InlineData(-1)]   // đã quá giờ 1 giây
    public void TuChoi_TrangThaiVanActiveNhungDaQuaGioKetThuc(int giayLech)
    {
        var kq = BidRules.Check(
            TaoYeuCau(ketThuc: BayGio.AddSeconds(giayLech)), BayGio);

        Assert.False(kq.IsValid);
        Assert.Equal(BidRejectReason.AuctionEnded, kq.Reason);
    }

    [Fact]
    public void TuChoi_ChuaDenGioBatDau()
    {
        var kq = BidRules.Check(
            TaoYeuCau(
                batDau: BayGio.AddHours(1),
                ketThuc: BayGio.AddHours(2)),
            BayGio);

        Assert.False(kq.IsValid);
        Assert.Equal(BidRejectReason.AuctionNotActive, kq.Reason);
    }

    [Theory]
    [InlineData(5_100_000L, true)]    // đúng bằng giá hiện tại + bước giá
    [InlineData(5_099_999L, false)]   // thiếu 1 đồng
    [InlineData(6_000_000L, true)]
    public void LuotThuHai_PhaiDatGiaHienTaiCongBuocGia(
        long soTien, bool hopLe)
    {
        var kq = BidRules.Check(
            TaoYeuCau(
                soTien: soTien,
                soLuotDaCo: 1,
                giaHienTai: 5_000_000),
            BayGio);

        Assert.Equal(hopLe, kq.IsValid);

        if (!hopLe)
        {
            Assert.Equal(BidRejectReason.BelowMinIncrement, kq.Reason);
            Assert.Equal(5_100_000, kq.MinAcceptableAmount);
        }
    }

    [Fact]
    public void TuChoi_MaNguoiTraGiaSaiDinhDang()
    {
        var yeuCau = TaoYeuCau();
        yeuCau.BidderId = "khong-phai-guid";

        var kq = BidRules.Check(yeuCau, BayGio);

        Assert.False(kq.IsValid);
        Assert.Equal(BidRejectReason.InvalidRequest, kq.Reason);
    }

    [Fact]
    public void TuChoi_SoTienKhongDuong()
    {
        var kq = BidRules.Check(TaoYeuCau(soTien: 0), BayGio);

        Assert.False(kq.IsValid);
        Assert.Equal(BidRejectReason.InvalidRequest, kq.Reason);
    }
}