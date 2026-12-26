namespace OrderImporter.Orders;

public sealed record OrderRow(
    int LineNumber,
    string OrderNo,
    DateOnly OrderDate,
    string Customer,
    string Email,
    string Phone,
    string Sku,
    int Quantity,
    decimal UnitPrice,
    string Currency,
    decimal Discount);
