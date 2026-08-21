using EbaySystem.Core.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace EbaySystem.Core.Data;

public class ListingRepository
{
    private const string BaseSelectSql = @"
        SELECT 
            l.ListingId, l.SellerId, u.Username AS SellerUsername,
            l.Title, l.Description, l.Category, l.Type, l.Status,
            l.Price, l.Quantity, l.EndsAt, l.CreatedAt,
            hb.HighestBid, hb.BidCount, hb.LeadingBidder
        FROM dbo.Listings l
        INNER JOIN dbo.Users u ON l.SellerId = u.UserId
        OUTER APPLY (
            SELECT 
                MAX(b.Amount) AS HighestBid,
                COUNT(b.BidId) AS BidCount,
                (SELECT TOP 1 bu.Username 
                 FROM dbo.Bids b2 
                 INNER JOIN dbo.Users bu ON b2.BidderId = bu.UserId 
                 WHERE b2.ListingId = l.ListingId 
                 ORDER BY b2.Amount DESC, b2.PlacedAt ASC) AS LeadingBidder
            FROM dbo.Bids b
            WHERE b.ListingId = l.ListingId
        ) hb ";

    public async Task<int> InsertAsync(Listing listing)
    {
        const string sql = @"
            INSERT INTO dbo.Listings (SellerId, Title, Description, Category, Type, Status, Price, Quantity, EndsAt, CreatedAt)
            OUTPUT INSERTED.ListingId
            VALUES (@SellerId, @Title, @Description, @Category, @Type, @Status, @Price, @Quantity, @EndsAt, @CreatedAt);";

        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);

        cmd.Parameters.Add("@SellerId", SqlDbType.Int).Value = listing.SellerId;
        cmd.Parameters.Add("@Title", SqlDbType.NVarChar, 120).Value = listing.Title.Trim();
        cmd.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = listing.Description.Trim();
        cmd.Parameters.Add("@Category", SqlDbType.NVarChar, 50).Value = listing.Category.Trim();
        cmd.Parameters.Add("@Type", SqlDbType.NVarChar, 20).Value = listing.Type.ToString();
        cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 20).Value = listing.Status.ToString();
        cmd.Parameters.Add("@Price", SqlDbType.Decimal).Value = listing.Price;
        cmd.Parameters.Add("@Quantity", SqlDbType.Int).Value = listing.Quantity;
        Db.AddParameter(cmd, "@EndsAt", listing.EndsAt, SqlDbType.DateTime2);
        cmd.Parameters.Add("@CreatedAt", SqlDbType.DateTime2).Value = listing.CreatedAt;

        var insertedId = (int)(await cmd.ExecuteScalarAsync() ?? 0);
        listing.ListingId = insertedId;
        return insertedId;
    }

    public async Task<Listing?> GetByIdAsync(int listingId, SqlConnection? externalConn = null, SqlTransaction? transaction = null)
    {
        string sql = BaseSelectSql + " WHERE l.ListingId = @ListingId;";

        bool disposeConn = externalConn == null;
        var conn = externalConn ?? await Db.OpenConnectionAsync();

        try
        {
            using var cmd = new SqlCommand(sql, conn, transaction);
            cmd.Parameters.Add("@ListingId", SqlDbType.Int).Value = listingId;

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapListing(reader);
            }
            return null;
        }
        finally
        {
            if (disposeConn) await conn.DisposeAsync();
        }
    }

    public async Task<List<Listing>> GetActiveAsync(string? category = null, ListingType? type = null)
    {
        string sql = BaseSelectSql + " WHERE l.Status = 'Active' ";

        if (!string.IsNullOrWhiteSpace(category) && category != "All Categories")
            sql += " AND l.Category = @Category ";
        if (type.HasValue)
            sql += " AND l.Type = @Type ";

        sql += " ORDER BY l.CreatedAt DESC;";

        var list = new List<Listing>();
        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);

        if (!string.IsNullOrWhiteSpace(category) && category != "All Categories")
            cmd.Parameters.Add("@Category", SqlDbType.NVarChar, 50).Value = category.Trim();
        if (type.HasValue)
            cmd.Parameters.Add("@Type", SqlDbType.NVarChar, 20).Value = type.Value.ToString();

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapListing(reader));
        }

        return list;
    }

    public async Task<List<Listing>> SearchAsync(string? keyword, string? category, ListingType? type, decimal? minPrice, decimal? maxPrice)
    {
        string sql = BaseSelectSql + " WHERE l.Status = 'Active' ";

        if (!string.IsNullOrWhiteSpace(keyword))
            sql += " AND (l.Title LIKE @Keyword OR l.Description LIKE @Keyword) ";
        if (!string.IsNullOrWhiteSpace(category) && category != "All Categories")
            sql += " AND l.Category = @Category ";
        if (type.HasValue)
            sql += " AND l.Type = @Type ";
        if (minPrice.HasValue)
            sql += " AND l.Price >= @MinPrice ";
        if (maxPrice.HasValue)
            sql += " AND l.Price <= @MaxPrice ";

        sql += " ORDER BY l.CreatedAt DESC;";

        var list = new List<Listing>();
        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);

        if (!string.IsNullOrWhiteSpace(keyword))
            cmd.Parameters.Add("@Keyword", SqlDbType.NVarChar, 100).Value = $"%{keyword.Trim()}%";
        if (!string.IsNullOrWhiteSpace(category) && category != "All Categories")
            cmd.Parameters.Add("@Category", SqlDbType.NVarChar, 50).Value = category.Trim();
        if (type.HasValue)
            cmd.Parameters.Add("@Type", SqlDbType.NVarChar, 20).Value = type.Value.ToString();
        if (minPrice.HasValue)
            cmd.Parameters.Add("@MinPrice", SqlDbType.Decimal).Value = minPrice.Value;
        if (maxPrice.HasValue)
            cmd.Parameters.Add("@MaxPrice", SqlDbType.Decimal).Value = maxPrice.Value;

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapListing(reader));
        }

        return list;
    }

    public async Task<List<Listing>> GetBySellerIdAsync(int sellerId)
    {
        string sql = BaseSelectSql + " WHERE l.SellerId = @SellerId ORDER BY l.CreatedAt DESC;";

        var list = new List<Listing>();
        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@SellerId", SqlDbType.Int).Value = sellerId;

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapListing(reader));
        }

        return list;
    }

    public async Task<List<Listing>> GetAllAsync()
    {
        string sql = BaseSelectSql + " ORDER BY l.ListingId DESC;";

        var list = new List<Listing>();
        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);
        using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            list.Add(MapListing(reader));
        }

        return list;
    }

    public async Task<List<Listing>> GetExpiredActiveAuctionsAsync(SqlConnection? externalConn = null, SqlTransaction? transaction = null)
    {
        string sql = BaseSelectSql + @"
            WHERE l.Type = 'Auction' 
              AND l.Status = 'Active' 
              AND l.EndsAt IS NOT NULL 
              AND l.EndsAt <= SYSUTCDATETIME();";

        bool disposeConn = externalConn == null;
        var conn = externalConn ?? await Db.OpenConnectionAsync();

        try
        {
            using var cmd = new SqlCommand(sql, conn, transaction);
            using var reader = await cmd.ExecuteReaderAsync();

            var list = new List<Listing>();
            while (await reader.ReadAsync())
            {
                list.Add(MapListing(reader));
            }
            return list;
        }
        finally
        {
            if (disposeConn) await conn.DisposeAsync();
        }
    }

    public async Task<bool> UpdateStatusAsync(int listingId, ListingStatus status, SqlConnection? externalConn = null, SqlTransaction? transaction = null)
    {
        const string sql = @"
            UPDATE dbo.Listings
            SET Status = @Status
            WHERE ListingId = @ListingId;";

        bool disposeConn = externalConn == null;
        var conn = externalConn ?? await Db.OpenConnectionAsync();

        try
        {
            using var cmd = new SqlCommand(sql, conn, transaction);
            cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 20).Value = status.ToString();
            cmd.Parameters.Add("@ListingId", SqlDbType.Int).Value = listingId;

            int rows = await cmd.ExecuteNonQueryAsync();
            return rows > 0;
        }
        finally
        {
            if (disposeConn) await conn.DisposeAsync();
        }
    }

    public async Task<bool> UpdateQuantityAndStatusAsync(int listingId, int newQuantity, ListingStatus status, SqlConnection conn, SqlTransaction transaction)
    {
        const string sql = @"
            UPDATE dbo.Listings
            SET Quantity = @Quantity,
                Status = @Status
            WHERE ListingId = @ListingId;";

        using var cmd = new SqlCommand(sql, conn, transaction);
        cmd.Parameters.Add("@Quantity", SqlDbType.Int).Value = newQuantity;
        cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 20).Value = status.ToString();
        cmd.Parameters.Add("@ListingId", SqlDbType.Int).Value = listingId;

        int rows = await cmd.ExecuteNonQueryAsync();
        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int listingId)
    {
        const string sql = @"
            DELETE FROM dbo.Listings
            WHERE ListingId = @ListingId;";

        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@ListingId", SqlDbType.Int).Value = listingId;

        int rows = await cmd.ExecuteNonQueryAsync();
        return rows > 0;
    }

    private static Listing MapListing(SqlDataReader reader)
    {
        var listing = new Listing
        {
            ListingId = reader.GetInt32(reader.GetOrdinal("ListingId")),
            SellerId = reader.GetInt32(reader.GetOrdinal("SellerId")),
            SellerUsername = reader.GetString(reader.GetOrdinal("SellerUsername")),
            Title = reader.GetString(reader.GetOrdinal("Title")),
            Description = reader.GetString(reader.GetOrdinal("Description")),
            Category = reader.GetString(reader.GetOrdinal("Category")),
            Type = Enum.Parse<ListingType>(reader.GetString(reader.GetOrdinal("Type")), true),
            Status = Enum.Parse<ListingStatus>(reader.GetString(reader.GetOrdinal("Status")), true),
            Price = reader.GetDecimal(reader.GetOrdinal("Price")),
            Quantity = reader.GetInt32(reader.GetOrdinal("Quantity")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
        };

        int endsAtOrdinal = reader.GetOrdinal("EndsAt");
        if (!reader.IsDBNull(endsAtOrdinal))
        {
            listing.EndsAt = reader.GetDateTime(endsAtOrdinal);
        }

        int highestBidOrdinal = reader.GetOrdinal("HighestBid");
        if (!reader.IsDBNull(highestBidOrdinal))
        {
            listing.CurrentHighestBid = reader.GetDecimal(highestBidOrdinal);
        }

        int bidCountOrdinal = reader.GetOrdinal("BidCount");
        if (!reader.IsDBNull(bidCountOrdinal))
        {
            listing.BidCount = reader.GetInt32(bidCountOrdinal);
        }

        int leadingBidderOrdinal = reader.GetOrdinal("LeadingBidder");
        if (!reader.IsDBNull(leadingBidderOrdinal))
        {
            listing.LeadingBidderUsername = reader.GetString(leadingBidderOrdinal);
        }

        return listing;
    }
}
