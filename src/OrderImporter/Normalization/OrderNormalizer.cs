namespace OrderImporter.Normalization;

// Tidies raw CSV text into a standard shape. Never rejects anything:
// bad values are passed through for the validator to catch later.
public static class OrderNormalizer
{
    // Assumption: every supplier in the file is Malaysian, so a local
    // number (leading 0) is rewritten with Malaysia's country code.
     private const string LocalPrefix = "0";
    private const string CountryCode = "+60";
    private static string TrimUpper(string value) => value.Trim().ToUpperInvariant();

    public static string NormalizeOrderNo(string orderNo) => TrimUpper(orderNo);

    public static string NormalizeSku(string sku) => TrimUpper(sku);

    public static string NormalizeCustomer(string customer)
    {
        var parts = customer.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', parts);
    }

    public static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }
   
    public static string NormalizePhone(string phone)
    {
        var digits = phone.Replace(" ", "").Replace("-", "");

        if (digits.StartsWith(LocalPrefix))
        {
            digits = CountryCode + digits.Substring(LocalPrefix.Length);
        }

        return digits;
    }
    
    public static string NormalizeCurrency(string currency)
    {
        var code = currency.Trim().ToUpperInvariant();

        return code switch
        {
            "RM" => "MYR",
            "S$" => "SGD",
            _ => code
        };
    }
}
