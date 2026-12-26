using OrderImporter.Parsing;

namespace OrderImporter.UnitTests;

public class OrderRowParserTests
{
    [Theory]
    [InlineData("89.90", 89.90)]
    [InlineData("1,299.90", 1299.90)]
    public void TryParsePrice_ValidAmount_ReturnsTrueWithValue(string value, decimal expected)
    {
        bool ok = OrderRowParser.TryParsePrice(value, out decimal price);

        Assert.True(ok);
        Assert.Equal(expected, price);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    public void TryParsePrice_NotANumber_ReturnsFalse(string value)
    {
        Assert.False(OrderRowParser.TryParsePrice(value, out _));
    }

    [Theory]
    [InlineData("2026-12-01")]
    [InlineData("01/12/2026")]
    [InlineData("1 Dec 2026")]
    public void TryParseDate_AcceptedFormats_ReturnsSameDate(string value)
    {
        bool ok = OrderRowParser.TryParseDate(value, out DateOnly date);

        Assert.True(ok);
        Assert.Equal(new DateOnly(2026, 12, 1), date);
    }

    [Theory]
    [InlineData("31/02/2026")]
    [InlineData("2026/12/01")]
    [InlineData("Dec 1 2026")]
    [InlineData("")]
    public void TryParseDate_BadFormatOrImpossibleDate_ReturnsFalse(string value)
    {
        Assert.False(OrderRowParser.TryParseDate(value, out _));
    }

    [Theory]
    [InlineData("10%", 10)]
    [InlineData("10", 10)]
    [InlineData("", 0)]
    public void TryParseDiscount_ValidOrBlank_ReturnsValue(string value, decimal expected)
    {
        bool ok = OrderRowParser.TryParseDiscount(value, out decimal discount);

        Assert.True(ok);
        Assert.Equal(expected, discount);
    }

    [Fact]
    public void TryParseDiscount_NotANumber_ReturnsFalse()
    {
        Assert.False(OrderRowParser.TryParseDiscount("abc", out _));
    }

    [Fact]
    public void TryParse_AllFieldsValid_ReturnsTypedRow()
    {
        var raw = ValidRaw();

        bool ok = OrderRowParser.TryParse(raw, out var row, out var errors);

        Assert.True(ok);
        Assert.Empty(errors);
        Assert.NotNull(row);
        Assert.Equal(new DateOnly(2026, 12, 1), row!.OrderDate);
        Assert.Equal(2, row.Quantity);
        Assert.Equal(1299.90m, row.UnitPrice);
        Assert.Equal(10m, row.Discount);
    }

    [Fact]
    public void TryParse_SeveralBadFields_ReportsEveryError()
    {
        var raw = ValidRaw() with { Quantity = "abc", UnitPrice = "oops", OrderDate = "nope" };

        bool ok = OrderRowParser.TryParse(raw, out var row, out var errors);

        Assert.False(ok);
        Assert.Null(row);
        Assert.Equal(3, errors.Count);
        Assert.Contains(errors, e => e.Field == "Qty");
        Assert.Contains(errors, e => e.Field == "UnitPrice");
        Assert.Contains(errors, e => e.Field == "OrderDate");
    }

    private static RawOrderRow ValidRaw() => new(
        LineNumber: 2,
        OrderNo: "ORD-1001",
        OrderDate: "2026-12-01",
        Customer: "Alice Tan",
        Email: "alice@example.com",
        Phone: "+60123456789",
        Sku: "KB-0042",
        Quantity: "2",
        UnitPrice: "1,299.90",
        Currency: "MYR",
        Discount: "10%");
}
