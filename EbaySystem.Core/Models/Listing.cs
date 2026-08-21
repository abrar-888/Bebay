namespace EbaySystem.Core.Models;

public class Listing
{
    public int ListingId { get; set; }
    public int SellerId { get; set; }
    public string SellerUsername { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public ListingType Type { get; set; }
    public ListingStatus Status { get; set; }
    public decimal Price { get; set; } // Fixed Price for DirectSale, Starting Price for Auction
    public int Quantity { get; set; } = 1;
    public DateTime? EndsAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Computed / Extended fields for display in DataGridViews
    public decimal? CurrentHighestBid { get; set; }
    public int BidCount { get; set; }
    public string? LeadingBidderUsername { get; set; }

    public bool IsAuction => Type == ListingType.Auction;
    public bool IsDirectSale => Type == ListingType.DirectSale;
    public bool HasEnded => EndsAt.HasValue && DateTime.UtcNow >= EndsAt.Value;

    public decimal EffectiveCurrentPrice => CurrentHighestBid ?? Price;

    public override string ToString()
    {
        return $"[{ListingId}] {Title} ({Type}) - ${(EffectiveCurrentPrice):N2} - Status: {Status}";
    }
}
