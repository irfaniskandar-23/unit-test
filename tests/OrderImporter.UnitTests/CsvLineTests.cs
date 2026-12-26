using OrderImporter.Parsing;

namespace OrderImporter.UnitTests;

public class CsvLineTests
{
    [Fact]
    public void Split_PlainFields_SplitsOnCommas()
    {
        var fields = CsvLine.Split("a,b,c");

        Assert.Equal(new[] { "a", "b", "c" }, fields);
    }

    [Fact]
    public void Split_QuotedFieldWithComma_KeepsItAsOneField()
    {
        var fields = CsvLine.Split("ORD-1001,\"1,299.90\",MYR");

        Assert.Equal(new[] { "ORD-1001", "1,299.90", "MYR" }, fields);
    }

    [Fact]
    public void Split_DoubledQuoteInsideQuotes_BecomesOneQuote()
    {
        var fields = CsvLine.Split("\"a\"\"b\",c");

        Assert.Equal(new[] { "a\"b", "c" }, fields);
    }

    [Fact]
    public void Split_TrailingEmptyField_IsPreserved()
    {
        var fields = CsvLine.Split("a,b,");

        Assert.Equal(new[] { "a", "b", "" }, fields);
    }
}
