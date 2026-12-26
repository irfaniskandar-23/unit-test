namespace OrderImporter.Orders;

public sealed record OrderGroup(string OrderNo, IReadOnlyList<OrderRow> Rows);
