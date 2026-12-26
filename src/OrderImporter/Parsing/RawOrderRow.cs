namespace OrderImporter.Parsing;

public sealed record RawOrderRow(
    int LineNumber,
    string OrderNo,
    string OrderDate,
    string Customer,
    string Email,
    string Phone,
    string Sku,
    string Quantity,
    string UnitPrice,
    string Currency,
    string Discount);
