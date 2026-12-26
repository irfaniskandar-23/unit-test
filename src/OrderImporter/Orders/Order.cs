namespace OrderImporter.Orders;

public sealed record OrderLine(string Sku, int Quantity, decimal UnitPrice, decimal Discount)
{
    public decimal LineTotal =>
        Math.Round(Quantity * UnitPrice * (1 - Discount / 100m), 2, MidpointRounding.AwayFromZero);
}

public sealed record Order(
    string OrderNo,
    DateOnly OrderDate,
    string Customer,
    string Email,
    string Phone,
    string Currency,
    IReadOnlyList<OrderLine> Lines)
{
    public decimal Total => Lines.Sum(line => line.LineTotal);
}
