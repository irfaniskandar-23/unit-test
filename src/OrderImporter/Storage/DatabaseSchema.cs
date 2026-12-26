using Npgsql;

namespace OrderImporter.Storage;

public static class DatabaseSchema
{
    private const string Sql = """
        CREATE TABLE IF NOT EXISTS orders (
            id          INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
            order_no    TEXT NOT NULL UNIQUE,
            order_date  DATE NOT NULL,
            customer    TEXT NOT NULL,
            email       TEXT NOT NULL,
            phone       TEXT,
            currency    TEXT NOT NULL,
            total       NUMERIC(14, 2) NOT NULL
        );

        CREATE TABLE IF NOT EXISTS order_lines (
            id          INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
            order_id    INTEGER NOT NULL REFERENCES orders (id),
            sku         TEXT NOT NULL,
            quantity    INTEGER NOT NULL CHECK (quantity > 0),
            unit_price  NUMERIC(12, 2) NOT NULL,
            discount    NUMERIC(5, 2) NOT NULL,
            line_total  NUMERIC(14, 2) NOT NULL
        );
        """;

    public static async Task EnsureCreatedAsync(NpgsqlConnection connection)
    {
        await using var command = new NpgsqlCommand(Sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
