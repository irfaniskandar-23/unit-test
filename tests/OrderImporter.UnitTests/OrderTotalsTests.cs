using OrderImporter.Orders;

namespace OrderImporter.UnitTests;

public class OrderTotalsTests
{
    [Fact]
    public void LineTotal_WithDiscount_AppliesPercentAndRounds()
    {
        var line = new OrderLine("KB-0042", Quantity: 2, UnitPrice: 1299.90m, Discount: 10m);

        Assert.Equal(2339.82m, line.LineTotal);
    }

    [Fact]
    public void LineTotal_NoDiscount_IsQuantityTimesPrice()
    {
        var line = new OrderLine("MS-0007", Quantity: 1, UnitPrice: 89.90m, Discount: 0m);

        Assert.Equal(89.90m, line.LineTotal);
    }

    [Fact]
    public void LineTotal_Midpoint_RoundsAwayFromZero()
    {
        var line = new OrderLine("XX-0001", Quantity: 1, UnitPrice: 0.05m, Discount: 10m);

        Assert.Equal(0.05m, line.LineTotal);
    }

    [Fact]
    public void Total_SumsRoundedLineTotals()
    {
        var order = new Order("ORD-1001", new DateOnly(2026, 12, 1), "Alice Tan",
            "alice@example.com", "+60123456789", "MYR",
            new[]
            {
                new OrderLine("KB-0042", 2, 1299.90m, 10m),
                new OrderLine("MS-0007", 1, 89.90m, 0m)
            });

        Assert.Equal(2429.72m, order.Total);
    }
}
