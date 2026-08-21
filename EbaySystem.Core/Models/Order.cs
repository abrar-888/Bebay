namespace EbaySystem.Core.Models;

public class Order
{
    public int OrderId { get; set; }
    public int ListingId { get; set; }
    public string ListingTitle { get; set; } = string.Empty;
    public int BuyerId { get; set; }
    public string BuyerUsername { get; set; } = string.Empty;
    public int SellerId { get; set; }
    public string SellerUsername { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal TotalPrice => UnitPrice * Quantity;
    public OrderSource Source { get; set; }
    public DateTime PlacedAt { get; set; } = DateTime.UtcNow;

    public override string ToString()
    {
        return $"Order #{OrderId}: {Quantity}x '{ListingTitle}' @ ${UnitPrice:N2} = ${TotalPrice:N2} ({Source})";
    }
}
