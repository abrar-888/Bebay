using EbaySystem.Core.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace EbaySystem.Core.Data;

public class BidRepository
{
    public async Task<int> InsertAsync(Bid bid, SqlConnection? externalConn = null, SqlTransaction? transaction = null)
    {
        const string sql = @"
            INSERT INTO dbo.Bids (ListingId, BidderId, Amount, PlacedAt)
            OUTPUT INSERTED.BidId
            VALUES (@ListingId, @BidderId, @Amount, @PlacedAt);";

        bool disposeConn = externalConn == null;
        var conn = externalConn ?? await Db.OpenConnectionAsync();

        try
        {
            using var cmd = new SqlCommand(sql, conn, transaction);
            cmd.Parameters.Add("@ListingId", SqlDbType.Int).Value = bid.ListingId;
            cmd.Parameters.Add("@BidderId", SqlDbType.Int).Value = bid.BidderId;
            cmd.Parameters.Add("@Amount", SqlDbType.Decimal).Value = bid.Amount;
            cmd.Parameters.Add("@PlacedAt", SqlDbType.DateTime2).Value = bid.PlacedAt;

            var insertedId = (int)(await cmd.ExecuteScalarAsync() ?? 0);
            bid.BidId = insertedId;
            return insertedId;
        }
        finally
        {
            if (disposeConn) await conn.DisposeAsync();
        }
    }

    public async Task<List<Bid>> GetByListingIdAsync(int listingId)
    {
        const string sql = @"
            SELECT b.BidId, b.ListingId, l.Title AS ListingTitle, b.BidderId, u.Username AS BidderUsername, b.Amount, b.PlacedAt
            FROM dbo.Bids b
            INNER JOIN dbo.Users u ON b.BidderId = u.UserId
            INNER JOIN dbo.Listings l ON b.ListingId = l.ListingId
            WHERE b.ListingId = @ListingId
            ORDER BY b.Amount DESC, b.PlacedAt ASC;";

        var list = new List<Bid>();
        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@ListingId", SqlDbType.Int).Value = listingId;

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapBid(reader));
        }

        return list;
    }

    public async Task<Bid?> GetHighestBidAsync(int listingId, SqlConnection? externalConn = null, SqlTransaction? transaction = null)
    {
        const string sql = @"
            SELECT TOP 1 b.BidId, b.ListingId, l.Title AS ListingTitle, b.BidderId, u.Username AS BidderUsername, b.Amount, b.PlacedAt
            FROM dbo.Bids b
            INNER JOIN dbo.Users u ON b.BidderId = u.UserId
            INNER JOIN dbo.Listings l ON b.ListingId = l.ListingId
            WHERE b.ListingId = @ListingId
            ORDER BY b.Amount DESC, b.PlacedAt ASC;";

        bool disposeConn = externalConn == null;
        var conn = externalConn ?? await Db.OpenConnectionAsync();

        try
        {
            using var cmd = new SqlCommand(sql, conn, transaction);
            cmd.Parameters.Add("@ListingId", SqlDbType.Int).Value = listingId;

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapBid(reader);
            }
            return null;
        }
        finally
        {
            if (disposeConn) await conn.DisposeAsync();
        }
    }

    public async Task<List<Bid>> GetByBidderIdAsync(int bidderId)
    {
        const string sql = @"
            SELECT b.BidId, b.ListingId, l.Title AS ListingTitle, b.BidderId, u.Username AS BidderUsername, b.Amount, b.PlacedAt
            FROM dbo.Bids b
            INNER JOIN dbo.Users u ON b.BidderId = u.UserId
            INNER JOIN dbo.Listings l ON b.ListingId = l.ListingId
            WHERE b.BidderId = @BidderId
            ORDER BY b.PlacedAt DESC;";

        var list = new List<Bid>();
        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@BidderId", SqlDbType.Int).Value = bidderId;

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapBid(reader));
        }

        return list;
    }

    public async Task<int> GetTotalCountAsync()
    {
        const string sql = "SELECT COUNT(*) FROM dbo.Bids;";
        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);
        return (int)(await cmd.ExecuteScalarAsync() ?? 0);
    }

    private static Bid MapBid(SqlDataReader reader)
    {
        return new Bid
        {
            BidId = reader.GetInt32(reader.GetOrdinal("BidId")),
            ListingId = reader.GetInt32(reader.GetOrdinal("ListingId")),
            ListingTitle = reader.GetString(reader.GetOrdinal("ListingTitle")),
            BidderId = reader.GetInt32(reader.GetOrdinal("BidderId")),
            BidderUsername = reader.GetString(reader.GetOrdinal("BidderUsername")),
            Amount = reader.GetDecimal(reader.GetOrdinal("Amount")),
            PlacedAt = reader.GetDateTime(reader.GetOrdinal("PlacedAt"))
        };
    }
}
