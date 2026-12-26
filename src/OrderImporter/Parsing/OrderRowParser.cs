using System.Globalization;
using OrderImporter.Orders;

namespace OrderImporter.Parsing;

public static class OrderRowParser
{
    private static readonly string[] DateFormats = { "yyyy-MM-dd", "dd/MM/yyyy", "d MMM yyyy" };

    // Strips thousands separators before parsing with the invariant culture.
    public static bool TryParsePrice(string value, out decimal price) =>
        decimal.TryParse(value.Replace(",", ""), NumberStyles.Number, CultureInfo.InvariantCulture, out price);

    public static bool TryParseDate(string value, out DateOnly date) =>
        DateOnly.TryParseExact(value.Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    public static bool TryParseDiscount(string value, out decimal discount)
    {
        discount = 0m;
        var trimmed = value.Trim();
        if (trimmed.Length == 0) return true;
        if (trimmed.EndsWith('%')) trimmed = trimmed[..^1];
        return decimal.TryParse(trimmed, NumberStyles.Number, CultureInfo.InvariantCulture, out discount);
    }

    public static bool TryParse(RawOrderRow raw, out OrderRow? row, out IReadOnlyList<FieldError> errors)
    {
        var found = new List<FieldError>();

        if (!TryParseDate(raw.OrderDate, out var date))
            found.Add(new FieldError("OrderDate", $"Unrecognized date (was {raw.OrderDate})"));

        if (!int.TryParse(raw.Quantity, NumberStyles.Integer, CultureInfo.InvariantCulture, out var quantity))
            found.Add(new FieldError("Qty", $"Must be a whole number (was {raw.Quantity})"));

        if (!TryParsePrice(raw.UnitPrice, out var price))
            found.Add(new FieldError("UnitPrice", $"Must be a number (was {raw.UnitPrice})"));

        if (!TryParseDiscount(raw.Discount, out var discount))
            found.Add(new FieldError("Discount", $"Must be a number (was {raw.Discount})"));

        errors = found;

        if (found.Count > 0)
        {
            row = null;
            return false;
        }

        row = new OrderRow(raw.LineNumber, raw.OrderNo, date, raw.Customer, raw.Email,
            raw.Phone, raw.Sku, quantity, price, raw.Currency, discount);
        return true;
    }
}
