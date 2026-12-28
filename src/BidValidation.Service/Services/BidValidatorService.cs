using Auction.Contracts.Bidding;
using BidValidation.Service.Rules;
using Grpc.Core;

namespace BidValidation.Service.Services;

public class BidValidatorService(
    ILogger<BidValidatorService> logger,
    TimeProvider timeProvider)
    : BidValidator.BidValidatorBase
{
    public override Task<ValidateBidReply> ValidateBid(
        ValidateBidRequest request,
        ServerCallContext context)
    {
        var ketQua = BidRules.Check(request, timeProvider.GetUtcNow());

        logger.LogInformation(
            "ValidateBid: phiên {AuctionId}, người trả giá {BidderId}, số tiền {Amount} => hợp lệ: {IsValid}, lý do: {Reason}",
            request.AuctionId,
            request.BidderId,
            request.Amount,
            ketQua.IsValid,
            ketQua.Reason);

        return Task.FromResult(ketQua);
    }
}