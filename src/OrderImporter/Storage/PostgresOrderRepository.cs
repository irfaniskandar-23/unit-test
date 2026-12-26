using Dapper;
using Npgsql;
using OrderImporter.Orders;

namespace OrderImporter.Storage;

public sealed class PostgresOrderRepository : IOrderRepository
{
    private readonly string _connectionString;

    public PostgresOrderRepository(string connectionString) => _connectionString = connectionString;

    public async Task<bool> SaveAsync(Order order)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        var orderId = await connection.ExecuteScalarAsync<int?>(
            """
            INSERT INTO orders (order_no, order_date, customer, email, phone, currency, total)
            VALUES (@OrderNo, @OrderDate, @Customer, @Email, @Phone, @Currency, @Total)
            ON CONFLICT (order_no) DO NOTHING
            RETURNING id;
            """,
            new
            {
                order.OrderNo,
                order.OrderDate,
                order.Customer,
                order.Email,
                order.Phone,
                order.Currency,
                order.Total
            },
            transaction);

        if (orderId is null)
        {
            await transaction.RollbackAsync();
            return false;
        }

        foreach (var line in order.Lines)
        {
            await connection.ExecuteAsync(
                """
                INSERT INTO order_lines (order_id, sku, quantity, unit_price, discount, line_total)
                VALUES (@OrderId, @Sku, @Quantity, @UnitPrice, @Discount, @LineTotal);
                """,
                new
                {
                    OrderId = orderId.Value,
                    line.Sku,
                    line.Quantity,
                    line.UnitPrice,
                    line.Discount,
                    line.LineTotal
                },
                transaction);
        }

        await transaction.CommitAsync();
        return true;
    }
}
