using Auction.Contracts.Bidding;

namespace BidValidation.Service.Rules;

// Các quy tắc kiểm tra lượt trả giá: BR-02, BR-03, BR-04, BR-05, BR-08.
// Là hàm thuần: không đọc DB, không tự lấy giờ => dễ viết unit test.
public static class BidRules
{
    public static ValidateBidReply Check(
        ValidateBidRequest request,
        DateTimeOffset bayGio)
    {
        if (!Guid.TryParse(request.BidderId, out var nguoiTraGia)
            || !Guid.TryParse(request.CreatorId, out var nguoiTao)
            || request.Amount <= 0
            || request.StartTimeUnixMs <= 0
            || request.EndTimeUnixMs <= 0)
        {
            return TuChoi(
                BidRejectReason.InvalidRequest,
                "Yêu cầu trả giá không hợp lệ.");
        }

        // BR-02: người tạo phiên không được tự trả giá
        if (nguoiTraGia == nguoiTao)
        {
            return TuChoi(
                BidRejectReason.SelfBidding,
                "Người tạo phiên không được tự trả giá cho phiên của mình.");
        }

        // BR-03: chỉ trả giá khi phiên đang hoạt động
        if (request.Status == AuctionStatus.Ended)
        {
            return TuChoi(
                BidRejectReason.AuctionEnded,
                "Phiên đấu giá đã kết thúc.");
        }

        if (request.Status != AuctionStatus.Active)
        {
            return TuChoi(
                BidRejectReason.AuctionNotActive,
                "Phiên đấu giá không ở trạng thái đang hoạt động.");
        }

        var batDau = DateTimeOffset.FromUnixTimeMilliseconds(
            request.StartTimeUnixMs);
        var ketThuc = DateTimeOffset.FromUnixTimeMilliseconds(
            request.EndTimeUnixMs);

        // BR-08: không nhận lượt trả giá từ thời điểm kết thúc theo giờ máy chủ
        if (bayGio >= ketThuc)
        {
            return TuChoi(
                BidRejectReason.AuctionEnded,
                "Phiên đấu giá đã kết thúc.");
        }

        if (bayGio < batDau)
        {
            return TuChoi(
                BidRejectReason.AuctionNotActive,
                "Phiên đấu giá chưa bắt đầu.");
        }

        // BR-04 (lượt đầu) và BR-05 (từ lượt thứ hai)
        bool laLuotDau = request.BidCount == 0;

        long toiThieu = laLuotDau
            ? request.StartingPrice
            : request.CurrentPrice + request.MinIncrement;

        if (request.Amount < toiThieu)
        {
            return laLuotDau
                ? TuChoi(
                    BidRejectReason.BelowStartingPrice,
                    $"Giá không được thấp hơn giá khởi điểm {toiThieu:N0} VNĐ.",
                    toiThieu)
                : TuChoi(
                    BidRejectReason.BelowMinIncrement,
                    $"Giá phải từ {toiThieu:N0} VNĐ trở lên (giá hiện tại cộng bước giá tối thiểu).",
                    toiThieu);
        }

        return new ValidateBidReply
        {
            IsValid = true,
            Reason = BidRejectReason.None,
            Message = "Lượt trả giá hợp lệ.",
            MinAcceptableAmount = toiThieu
        };
    }

    private static ValidateBidReply TuChoi(
        BidRejectReason lyDo,
        string thongBao,
        long toiThieu = 0) => new()
        {
            IsValid = false,
            Reason = lyDo,
            Message = thongBao,
            MinAcceptableAmount = toiThieu
        };
}