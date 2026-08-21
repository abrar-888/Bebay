namespace EbaySystem.Core.Models;

public enum UserRole
{
    Admin,
    Buyer,
    Seller
}

public enum ListingType
{
    DirectSale,
    Auction
}

public enum ListingStatus
{
    Active,
    Sold,
    Cancelled,
    Expired
}

public enum OrderSource
{
    DirectBuy,
    AuctionWin
}
