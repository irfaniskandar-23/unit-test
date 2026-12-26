using OrderImporter.Orders;

namespace OrderImporter.Storage;

public interface IOrderRepository
{
    // Returns false when an order with the same order number already exists.
    Task<bool> SaveAsync(Order order);
}
