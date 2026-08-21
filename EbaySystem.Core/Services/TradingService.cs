using EbaySystem.Core.Data;
using EbaySystem.Core.Models;
using Microsoft.Data.SqlClient;

namespace EbaySystem.Core.Services;

public class TradingService
{
    private readonly UserRepository _userRepository;
    private readonly ListingRepository _listingRepository;
    private readonly BidRepository _bidRepository;
    private readonly OrderRepository _orderRepository;

    public TradingService(
        UserRepository? userRepository = null,
        ListingRepository? listingRepository = null,
        BidRepository? bidRepository = null,
        OrderRepository? orderRepository = null)
    {
        _userRepository = userRepository ?? new UserRepository();
        _listingRepository = listingRepository ?? new ListingRepository();
        _bidRepository = bidRepository ?? new BidRepository();
        _orderRepository = orderRepository ?? new OrderRepository();
    }

    /// <summary>
    /// Executes the Buy Now flow with full ADO.NET SqlTransaction consistency.
    /// </summary>
    public async Task<(bool Success, string Message, Order? Order)> BuyNowAsync(
        int buyerId,
        int listingId,
        int quantity)
    {
        if (quantity <= 0)
            return (false, "Quantity must be at least 1.", null);

        var listing = await _listingRepository.GetByIdAsync(listingId);
        if (listing == null)
            return (false, "Listing not found.", null);

        if (listing.Status != ListingStatus.Active)
            return (false, $"Cannot purchase listing with status '{listing.Status}'.", null);

        if (listing.Type != ListingType.DirectSale)
            return (false, "This item is an auction. Please place a bid instead.", null);

        if (listing.SellerId == buyerId)
            return (false, "You cannot purchase your own listing.", null);

        if (listing.Quantity < quantity)
            return (false, $"Requested quantity ({quantity}) exceeds available stock ({listing.Quantity}).", null);

        var buyer = await _userRepository.GetByIdAsync(buyerId);
        if (buyer == null || !buyer.IsActive)
            return (false, "Buyer account not found or inactive.", null);

        var seller = await _userRepository.GetByIdAsync(listing.SellerId);
        if (seller == null || !seller.IsActive)
            return (false, "Seller account not found or inactive.", null);

        decimal totalCost = listing.Price * quantity;
        if (buyer.Balance < totalCost)
        {
            return (false, $"Insufficient funds. Total cost is ${totalCost:N2}, but your balance is ${buyer.Balance:N2}.", null);
        }

        // Execute transaction atomically
        using var conn = await Db.OpenConnectionAsync();
        using var tx = conn.BeginTransaction();

        try
        {
            // 1. Deduct from Buyer
            decimal newBuyerBalance = buyer.Balance - totalCost;
            await _userRepository.UpdateBalanceAsync(buyer.UserId, newBuyerBalance, conn, tx);

            // 2. Credit to Seller
            decimal newSellerBalance = seller.Balance + totalCost;
            await _userRepository.UpdateBalanceAsync(seller.UserId, newSellerBalance, conn, tx);

            // 3. Update Listing Quantity & Status
            int remainingQuantity = listing.Quantity - quantity;
            var newStatus = remainingQuantity == 0 ? ListingStatus.Sold : ListingStatus.Active;
            await _listingRepository.UpdateQuantityAndStatusAsync(listing.ListingId, remainingQuantity, newStatus, conn, tx);

            // 4. Create Order Record
            var order = new Order
            {
                ListingId = listing.ListingId,
                ListingTitle = listing.Title,
                BuyerId = buyer.UserId,
                BuyerUsername = buyer.Username,
                SellerId = seller.UserId,
                SellerUsername = seller.Username,
                UnitPrice = listing.Price,
                Quantity = quantity,
                Source = OrderSource.DirectBuy,
                PlacedAt = DateTime.UtcNow
            };

            int orderId = await _orderRepository.InsertAsync(order, conn, tx);
            order.OrderId = orderId;

            // Commit all changes
            tx.Commit();

            return (true, $"Purchase successful! Order #{orderId} created for ${totalCost:N2}.", order);
        }
        catch (Exception ex)
        {
            try { tx.Rollback(); } catch { /* ignore rollback error */ }
            return (false, $"Transaction failed: {ex.Message}", null);
        }
    }

    /// <summary>
    /// Places a bid on an active auction with validation rules.
    /// </summary>
    public async Task<(bool Success, string Message, Bid? Bid)> PlaceBidAsync(
        int bidderId,
        int listingId,
        decimal amount)
    {
        if (amount <= 0)
            return (false, "Bid amount must be greater than $0.00.", null);

        var listing = await _listingRepository.GetByIdAsync(listingId);
        if (listing == null)
            return (false, "Auction listing not found.", null);

        if (listing.Type != ListingType.Auction)
            return (false, "This item is not an auction.", null);

        if (listing.Status != ListingStatus.Active)
            return (false, $"Cannot place a bid on an auction that is '{listing.Status}'.", null);

        if (listing.EndsAt.HasValue && DateTime.UtcNow >= listing.EndsAt.Value)
        {
            // Auto-settle on access
            await SettleAuctionsAsync();
            return (false, "This auction has ended.", null);
        }

        if (listing.SellerId == bidderId)
            return (false, "You cannot bid on your own auction.", null);

        var bidder = await _userRepository.GetByIdAsync(bidderId);
        if (bidder == null || !bidder.IsActive)
            return (false, "Bidder account not found or inactive.", null);

        if (bidder.Balance < amount)
            return (false, $"Your balance (${bidder.Balance:N2}) is insufficient to cover this bid of ${amount:N2}.", null);

        var highestBid = await _bidRepository.GetHighestBidAsync(listingId);
        if (highestBid != null)
        {
            if (amount <= highestBid.Amount)
            {
                return (false, $"Bid rejected. Your bid of ${amount:N2} must be higher than the current highest bid of ${highestBid.Amount:N2}.", null);
            }
        }
        else
        {
            if (amount < listing.Price)
            {
                return (false, $"Bid rejected. Your bid of ${amount:N2} must be at least the starting price of ${listing.Price:N2}.", null);
            }
        }

        var newBid = new Bid
        {
            ListingId = listing.ListingId,
            ListingTitle = listing.Title,
            BidderId = bidder.UserId,
            BidderUsername = bidder.Username,
            Amount = amount,
            PlacedAt = DateTime.UtcNow
        };

        int bidId = await _bidRepository.InsertAsync(newBid);
        if (bidId > 0)
        {
            return (true, $"Bid of ${amount:N2} placed successfully! You are now the leading bidder.", newBid);
        }

        return (false, "Failed to record bid in database.", null);
    }

    /// <summary>
    /// Scans and settles all auctions whose end time has passed.
    /// Highest bidder wins; funds transfer; order is generated.
    /// </summary>
    public async Task<(int SettledCount, int ExpiredCount)> SettleAuctionsAsync()
    {
        var expiredAuctions = await _listingRepository.GetExpiredActiveAuctionsAsync();
        int settled = 0;
        int expired = 0;

        foreach (var auction in expiredAuctions)
        {
            var result = await SettleSingleAuctionAsync(auction);
            if (result == ListingStatus.Sold) settled++;
            else if (result == ListingStatus.Expired) expired++;
        }

        return (settled, expired);
    }

    /// <summary>
    /// Forces immediate settlement of an active auction.
    /// </summary>
    public async Task<(bool Success, string Message, ListingStatus FinalStatus)> CloseAuctionNowAsync(
        int listingId,
        int callerUserId,
        bool isAdmin)
    {
        var listing = await _listingRepository.GetByIdAsync(listingId);
        if (listing == null)
            return (false, "Auction not found.", ListingStatus.Cancelled);

        if (listing.Type != ListingType.Auction)
            return (false, "Item is not an auction.", listing.Status);

        if (listing.Status != ListingStatus.Active)
            return (false, $"Auction is already '{listing.Status}'.", listing.Status);

        if (!isAdmin && listing.SellerId != callerUserId)
            return (false, "You do not have permission to close this auction.", listing.Status);

        var finalStatus = await SettleSingleAuctionAsync(listing);
        string message = finalStatus == ListingStatus.Sold
            ? "Auction successfully closed and sold to the highest bidder!"
            : "Auction closed with no valid winner; marked as Expired.";

        return (true, message, finalStatus);
    }

    private async Task<ListingStatus> SettleSingleAuctionAsync(Listing auction)
    {
        var highestBid = await _bidRepository.GetHighestBidAsync(auction.ListingId);
        if (highestBid == null)
        {
            // No bids -> Expired
            await _listingRepository.UpdateStatusAsync(auction.ListingId, ListingStatus.Expired);
            return ListingStatus.Expired;
        }

        var winner = await _userRepository.GetByIdAsync(highestBid.BidderId);
        var seller = await _userRepository.GetByIdAsync(auction.SellerId);

        // Winner can still pay?
        if (winner == null || !winner.IsActive || seller == null || winner.Balance < highestBid.Amount)
        {
            await _listingRepository.UpdateStatusAsync(auction.ListingId, ListingStatus.Expired);
            return ListingStatus.Expired;
        }

        // Execute settlement in SqlTransaction
        using var conn = await Db.OpenConnectionAsync();
        using var tx = conn.BeginTransaction();

        try
        {
            // 1. Deduct winner balance
            decimal newWinnerBalance = winner.Balance - highestBid.Amount;
            await _userRepository.UpdateBalanceAsync(winner.UserId, newWinnerBalance, conn, tx);

            // 2. Credit seller balance
            decimal newSellerBalance = seller.Balance + highestBid.Amount;
            await _userRepository.UpdateBalanceAsync(seller.UserId, newSellerBalance, conn, tx);

            // 3. Mark listing as Sold
            await _listingRepository.UpdateStatusAsync(auction.ListingId, ListingStatus.Sold, conn, tx);

            // 4. Create Order (Source = AuctionWin)
            var order = new Order
            {
                ListingId = auction.ListingId,
                BuyerId = winner.UserId,
                SellerId = seller.UserId,
                UnitPrice = highestBid.Amount,
                Quantity = 1,
                Source = OrderSource.AuctionWin,
                PlacedAt = DateTime.UtcNow
            };
            await _orderRepository.InsertAsync(order, conn, tx);

            tx.Commit();
            return ListingStatus.Sold;
        }
        catch
        {
            try { tx.Rollback(); } catch { }
            return ListingStatus.Expired;
        }
    }
}
