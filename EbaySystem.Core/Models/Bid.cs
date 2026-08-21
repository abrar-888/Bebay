namespace EbaySystem.Core.Models;

public class Bid
{
    public int BidId { get; set; }
    public int ListingId { get; set; }
    public string ListingTitle { get; set; } = string.Empty;
    public int BidderId { get; set; }
    public string BidderUsername { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime PlacedAt { get; set; } = DateTime.UtcNow;

    public override string ToString()
    {
        return $"Bid #{BidId}: ${Amount:N2} on Listing #{ListingId} by {BidderUsername} at {PlacedAt:yyyy-MM-dd HH:mm}";
    }
}
