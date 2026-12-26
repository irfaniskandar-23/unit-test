using OrderImporter.Normalization;

namespace OrderImporter.UnitTests;

public class OrderNormalizerTests
{
    // ---------- OrderNo: trim + uppercase ----------

    [Theory]
    [InlineData("ord-1001", "ORD-1001")]
    [InlineData(" ORD-1001 ", "ORD-1001")]
    [InlineData("", "")]
    public void NormalizeOrderNo_TrimsAndUppercases(string input, string expected)
    {
        Assert.Equal(expected, OrderNormalizer.NormalizeOrderNo(input));
    }

    // ---------- Sku: trim + uppercase ----------

    [Theory]
    [InlineData("kb-0042", "KB-0042")]
    [InlineData("  ms-0007 ", "MS-0007")]
    public void NormalizeSku_TrimsAndUppercases(string input, string expected)
    {
        Assert.Equal(expected, OrderNormalizer.NormalizeSku(input));
    }

    // ---------- Customer: trim + collapse repeated spaces ----------

    [Theory]
    [InlineData("  Alice   Tan ", "Alice Tan")]
    [InlineData("Bob Lee", "Bob Lee")]
    [InlineData("O'Brien", "O'Brien")]
    public void NormalizeCustomer_CollapsesWhitespace(string input, string expected)
    {
        Assert.Equal(expected, OrderNormalizer.NormalizeCustomer(input));
    }

    // ---------- Email: trim + lowercase ----------

    [Theory]
    [InlineData(" ALICE@Example.com", "alice@example.com")]
    [InlineData("bob@example.com", "bob@example.com")]
    public void NormalizeEmail_TrimsAndLowercases(string input, string expected)
    {
        Assert.Equal(expected, OrderNormalizer.NormalizeEmail(input));
    }

    // ---------- Phone: strip spaces/dashes, leading 0 -> +60 ----------

    [Theory]
    [InlineData("012-345 6789", "+60123456789")]
    [InlineData("+60123456789", "+60123456789")]
    [InlineData("", "")]
    public void NormalizePhone_StripsSeparatorsAndAddsCountryCode(string input, string expected)
    {
        Assert.Equal(expected, OrderNormalizer.NormalizePhone(input));
    }

    // ---------- Currency: map local symbols to ISO codes ----------

    [Theory]
    [InlineData("RM", "MYR")]
    [InlineData("rm", "MYR")]
    [InlineData("S$", "SGD")]
    [InlineData("MYR", "MYR")]
    [InlineData("EUR", "EUR")]
    public void NormalizeCurrency_MapsLocalSymbols(string input, string expected)
    {
        Assert.Equal(expected, OrderNormalizer.NormalizeCurrency(input));
    }
}
