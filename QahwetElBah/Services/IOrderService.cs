using QahwetElBah.Models;
using QahwetElBah.ViewModels;

namespace QahwetElBah.Services;

public interface IOrderService
{
    Task<Order> CreateOrderAsync(CheckoutInput input, CancellationToken cancellationToken = default);
    Task<Order?> GetOrderAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Order>> GetActiveOrdersAsync(CancellationToken cancellationToken = default);
    Task AdvanceStatusAsync(int id, OrderStatus expectedStatus, CancellationToken cancellationToken = default);
    Task CloseBillAsync(int id, CancellationToken cancellationToken = default);
    decimal CalculateTotal(Order order);
}
