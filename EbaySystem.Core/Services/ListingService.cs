using EbaySystem.Core.Data;
using EbaySystem.Core.Models;

namespace EbaySystem.Core.Services;

public class ListingService
{
    private readonly ListingRepository _listingRepository;
    private readonly BidRepository _bidRepository;
    private readonly UserRepository _userRepository;

    public ListingService(
        ListingRepository? listingRepository = null,
        BidRepository? bidRepository = null,
        UserRepository? userRepository = null)
    {
        _listingRepository = listingRepository ?? new ListingRepository();
        _bidRepository = bidRepository ?? new BidRepository();
        _userRepository = userRepository ?? new UserRepository();
    }

    public async Task<(bool Success, string Message, Listing? Listing)> CreateDirectSaleAsync(
        int sellerId,
        string title,
        string description,
        string category,
        decimal price,
        int quantity)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length < 3)
            return (false, "Title must be at least 3 characters long.", null);

        if (string.IsNullOrWhiteSpace(category))
            return (false, "Category is required.", null);

        if (price <= 0)
            return (false, "Price must be greater than $0.00.", null);

        if (quantity < 1)
            return (false, "Quantity must be at least 1.", null);

        var seller = await _userRepository.GetByIdAsync(sellerId);
        if (seller == null || !seller.IsActive)
            return (false, "Seller account not found or inactive.", null);

        if (seller.Role != UserRole.Seller && seller.Role != UserRole.Admin)
            return (false, "Only Sellers and Admins can create listings.", null);

        var listing = new Listing
        {
            SellerId = sellerId,
            Title = title.Trim(),
            Description = description?.Trim() ?? string.Empty,
            Category = category.Trim(),
            Type = ListingType.DirectSale,
            Status = ListingStatus.Active,
            Price = price,
            Quantity = quantity,
            EndsAt = null,
            CreatedAt = DateTime.UtcNow
        };

        int listingId = await _listingRepository.InsertAsync(listing);
        if (listingId > 0)
        {
            listing.SellerUsername = seller.Username;
            return (true, "Direct sale listing created successfully!", listing);
        }

        return (false, "Failed to create listing in database.", null);
    }

    public async Task<(bool Success, string Message, Listing? Listing)> CreateAuctionAsync(
        int sellerId,
        string title,
        string description,
        string category,
        decimal startingPrice,
        TimeSpan duration)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length < 3)
            return (false, "Title must be at least 3 characters long.", null);

        if (string.IsNullOrWhiteSpace(category))
            return (false, "Category is required.", null);

        if (startingPrice <= 0)
            return (false, "Starting price must be greater than $0.00.", null);

        if (duration.TotalMinutes < 1)
            return (false, "Auction duration must be at least 1 minute.", null);

        var seller = await _userRepository.GetByIdAsync(sellerId);
        if (seller == null || !seller.IsActive)
            return (false, "Seller account not found or inactive.", null);

        if (seller.Role != UserRole.Seller && seller.Role != UserRole.Admin)
            return (false, "Only Sellers and Admins can create listings.", null);

        var listing = new Listing
        {
            SellerId = sellerId,
            Title = title.Trim(),
            Description = description?.Trim() ?? string.Empty,
            Category = category.Trim(),
            Type = ListingType.Auction,
            Status = ListingStatus.Active,
            Price = startingPrice,
            Quantity = 1,
            EndsAt = DateTime.UtcNow.Add(duration),
            CreatedAt = DateTime.UtcNow
        };

        int listingId = await _listingRepository.InsertAsync(listing);
        if (listingId > 0)
        {
            listing.SellerUsername = seller.Username;
            return (true, "Auction listing created successfully!", listing);
        }

        return (false, "Failed to create auction in database.", null);
    }

    public async Task<List<Listing>> GetActiveListingsAsync(string? category = null, ListingType? type = null)
    {
        return await _listingRepository.GetActiveAsync(category, type);
    }

    public async Task<List<Listing>> SearchListingsAsync(
        string? keyword,
        string? category,
        ListingType? type,
        decimal? minPrice,
        decimal? maxPrice)
    {
        return await _listingRepository.SearchAsync(keyword, category, type, minPrice, maxPrice);
    }

    public async Task<List<Listing>> GetSellerListingsAsync(int sellerId)
    {
        return await _listingRepository.GetBySellerIdAsync(sellerId);
    }

    public async Task<(Listing? Listing, List<Bid> Bids)> GetListingDetailsAsync(int listingId)
    {
        var listing = await _listingRepository.GetByIdAsync(listingId);
        var bids = await _bidRepository.GetByListingIdAsync(listingId);
        return (listing, bids);
    }

    public async Task<(bool Success, string Message)> CancelListingAsync(int callerUserId, int listingId, bool isAdmin = false)
    {
        var listing = await _listingRepository.GetByIdAsync(listingId);
        if (listing == null)
            return (false, "Listing not found.");

        if (listing.Status != ListingStatus.Active)
            return (false, $"Cannot cancel listing with status '{listing.Status}'.");

        if (!isAdmin && listing.SellerId != callerUserId)
            return (false, "You do not have permission to cancel this listing.");

        // Business Rule: Seller cannot cancel an auction that already has bids; Admin can force-cancel
        if (listing.Type == ListingType.Auction && !isAdmin)
        {
            var bids = await _bidRepository.GetByListingIdAsync(listingId);
            if (bids.Count > 0)
            {
                return (false, "Sellers cannot cancel an auction that has active bids.");
            }
        }

        bool updated = await _listingRepository.UpdateStatusAsync(listingId, ListingStatus.Cancelled);
        if (updated)
        {
            return (true, "Listing has been successfully cancelled.");
        }

        return (false, "Failed to update listing status in database.");
    }
}
