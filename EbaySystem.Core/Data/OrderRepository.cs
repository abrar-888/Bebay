using EbaySystem.Core.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace EbaySystem.Core.Data;

public class OrderRepository
{
    private const string BaseSelectSql = @"
        SELECT 
            o.OrderId, o.ListingId, l.Title AS ListingTitle,
            o.BuyerId, bu.Username AS BuyerUsername,
            o.SellerId, su.Username AS SellerUsername,
            o.UnitPrice, o.Quantity, o.Source, o.PlacedAt
        FROM dbo.Orders o
        INNER JOIN dbo.Listings l ON o.ListingId = l.ListingId
        INNER JOIN dbo.Users bu ON o.BuyerId = bu.UserId
        INNER JOIN dbo.Users su ON o.SellerId = su.UserId ";

    public async Task<int> InsertAsync(Order order, SqlConnection? externalConn = null, SqlTransaction? transaction = null)
    {
        const string sql = @"
            INSERT INTO dbo.Orders (ListingId, BuyerId, SellerId, UnitPrice, Quantity, Source, PlacedAt)
            OUTPUT INSERTED.OrderId
            VALUES (@ListingId, @BuyerId, @SellerId, @UnitPrice, @Quantity, @Source, @PlacedAt);";

        bool disposeConn = externalConn == null;
        var conn = externalConn ?? await Db.OpenConnectionAsync();

        try
        {
            using var cmd = new SqlCommand(sql, conn, transaction);
            cmd.Parameters.Add("@ListingId", SqlDbType.Int).Value = order.ListingId;
            cmd.Parameters.Add("@BuyerId", SqlDbType.Int).Value = order.BuyerId;
            cmd.Parameters.Add("@SellerId", SqlDbType.Int).Value = order.SellerId;
            cmd.Parameters.Add("@UnitPrice", SqlDbType.Decimal).Value = order.UnitPrice;
            cmd.Parameters.Add("@Quantity", SqlDbType.Int).Value = order.Quantity;
            cmd.Parameters.Add("@Source", SqlDbType.NVarChar, 20).Value = order.Source.ToString();
            cmd.Parameters.Add("@PlacedAt", SqlDbType.DateTime2).Value = order.PlacedAt;

            var insertedId = (int)(await cmd.ExecuteScalarAsync() ?? 0);
            order.OrderId = insertedId;
            return insertedId;
        }
        finally
        {
            if (disposeConn) await conn.DisposeAsync();
        }
    }

    public async Task<Order?> GetByIdAsync(int orderId)
    {
        string sql = BaseSelectSql + " WHERE o.OrderId = @OrderId;";

        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapOrder(reader);
        }
        return null;
    }

    public async Task<List<Order>> GetByBuyerIdAsync(int buyerId)
    {
        string sql = BaseSelectSql + " WHERE o.BuyerId = @BuyerId ORDER BY o.PlacedAt DESC;";

        var list = new List<Order>();
        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@BuyerId", SqlDbType.Int).Value = buyerId;

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapOrder(reader));
        }

        return list;
    }

    public async Task<List<Order>> GetBySellerIdAsync(int sellerId)
    {
        string sql = BaseSelectSql + " WHERE o.SellerId = @SellerId ORDER BY o.PlacedAt DESC;";

        var list = new List<Order>();
        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@SellerId", SqlDbType.Int).Value = sellerId;

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapOrder(reader));
        }

        return list;
    }

    public async Task<List<Order>> GetAllAsync()
    {
        string sql = BaseSelectSql + " ORDER BY o.PlacedAt DESC;";

        var list = new List<Order>();
        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);
        using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            list.Add(MapOrder(reader));
        }

        return list;
    }

    public async Task<decimal> GetTotalTradingVolumeAsync()
    {
        const string sql = "SELECT ISNULL(SUM(UnitPrice * Quantity), 0) FROM dbo.Orders;";
        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);
        var result = await cmd.ExecuteScalarAsync();
        return Convert.ToDecimal(result);
    }

    private static Order MapOrder(SqlDataReader reader)
    {
        return new Order
        {
            OrderId = reader.GetInt32(reader.GetOrdinal("OrderId")),
            ListingId = reader.GetInt32(reader.GetOrdinal("ListingId")),
            ListingTitle = reader.GetString(reader.GetOrdinal("ListingTitle")),
            BuyerId = reader.GetInt32(reader.GetOrdinal("BuyerId")),
            BuyerUsername = reader.GetString(reader.GetOrdinal("BuyerUsername")),
            SellerId = reader.GetInt32(reader.GetOrdinal("SellerId")),
            SellerUsername = reader.GetString(reader.GetOrdinal("SellerUsername")),
            UnitPrice = reader.GetDecimal(reader.GetOrdinal("UnitPrice")),
            Quantity = reader.GetInt32(reader.GetOrdinal("Quantity")),
            Source = Enum.Parse<OrderSource>(reader.GetString(reader.GetOrdinal("Source")), true),
            PlacedAt = reader.GetDateTime(reader.GetOrdinal("PlacedAt"))
        };
    }
}
