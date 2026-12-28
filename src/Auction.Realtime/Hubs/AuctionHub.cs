using Microsoft.AspNetCore.SignalR;

namespace Auction.Realtime.Hubs;

public class AuctionHub(ILogger<AuctionHub> logger) : Hub
{
    // Tên sự kiện mà server gửi xuống client
    public const string SuKienBidAccepted = "BidAccepted";
    public const string SuKienAuctionClosed = "AuctionClosed";
    public static string TenNhom(Guid auctionId) => $"auction-{auctionId}";

    // Client gọi hàm này để bắt đầu theo dõi một phiên
    public async Task JoinAuction(Guid auctionId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, TenNhom(auctionId));

        logger.LogInformation(
            "Kết nối {ConnectionId} bắt đầu theo dõi phiên {AuctionId}",
            Context.ConnectionId, auctionId);
    }

    // Client gọi hàm này để thôi theo dõi
    public async Task LeaveAuction(Guid auctionId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, TenNhom(auctionId));

        logger.LogInformation(
            "Kết nối {ConnectionId} thôi theo dõi phiên {AuctionId}",
            Context.ConnectionId, auctionId);
    }
}