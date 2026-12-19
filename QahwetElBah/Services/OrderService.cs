using Microsoft.EntityFrameworkCore;
using QahwetElBah.Data;
using QahwetElBah.Models;
using QahwetElBah.ViewModels;

namespace QahwetElBah.Services;

public class OrderService(QahwetElBahDbContext db, ICartService cart, TimeProvider clock) : IOrderService
{
    public async Task<Order> CreateOrderAsync(CheckoutInput input, CancellationToken cancellationToken = default)
    {
        var lines = cart.GetItems();
        if (lines.Count == 0)
            throw new InvalidOperationException("الطلبات فاضية.. اطلب حاجة تسند قلبك!");
        if (string.IsNullOrWhiteSpace(input.CustomerName) || input.CustomerName.Length > 60)
            throw new InvalidOperationException("قولنا اسمك يا غالي، في حدود 60 حرف.");
        if (!input.IsTakeaway && (input.TableNumber is null or < 1 or > 999))
            throw new InvalidOperationException("اكتب رقم الترابيزة أو اختار تيك أواي.");
        if (lines.Any(x => x.Quantity is < 1 or > 99))
            throw new InvalidOperationException("كمية الطلب مش مظبوطة، راجع طلباتك.");

        var ids = lines.Select(x => x.MenuItemId).ToArray();
        var menuItems = await db.MenuItems.Where(x => ids.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        if (lines.Any(x => !menuItems.TryGetValue(x.MenuItemId, out var item) || !item.IsAvailable))
            throw new InvalidOperationException("في صنف خلص، شيله من طلباتك وجرب تاني.");

        var order = new Order
        {
            CustomerName = input.CustomerName.Trim(),
            TableNumber = input.IsTakeaway ? null : input.TableNumber,
            IsTakeaway = input.IsTakeaway,
            Status = OrderStatus.New,
            CreatedAt = clock.GetUtcNow().UtcDateTime,
            Items = lines.Select(x => new OrderItem
            {
                MenuItemId = x.MenuItemId,
                Quantity = x.Quantity,
                // The database price at checkout is authoritative, never the session price.
                UnitPrice = menuItems[x.MenuItemId].Price
            }).ToList()
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);
        cart.Clear();
        return order;
    }

    public Task<Order?> GetOrderAsync(int id, CancellationToken cancellationToken = default) =>
        db.Orders.AsNoTracking().Include(x => x.Items).ThenInclude(x => x.MenuItem)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Order>> GetActiveOrdersAsync(CancellationToken cancellationToken = default) =>
        await db.Orders.AsNoTracking().Include(x => x.Items).ThenInclude(x => x.MenuItem)
            .Where(x => x.Status != OrderStatus.Paid).OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

    public async Task AdvanceStatusAsync(int id, OrderStatus expectedStatus, CancellationToken cancellationToken = default)
    {
        var order = await db.Orders.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new InvalidOperationException("الطلب ده مش موجود.");
        if (order.Status != expectedStatus)
            throw new InvalidOperationException("حالة الطلب اتغيّرت، حدّث الصفحة وجرب تاني.");

        order.Status = order.Status switch
        {
            OrderStatus.New => OrderStatus.Preparing,
            OrderStatus.Preparing => OrderStatus.Served,
            OrderStatus.Served => OrderStatus.Paid,
            _ => throw new InvalidOperationException("الطلب ده اتدفع خلاص.")
        };

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException("حالة الطلب اتغيّرت، حدّث الصفحة وجرب تاني.");
        }
    }

    public Task CloseBillAsync(int id, CancellationToken cancellationToken = default) =>
        AdvanceStatusAsync(id, OrderStatus.Served, cancellationToken);

    public decimal CalculateTotal(Order order) => order.Items.Sum(x => x.UnitPrice * x.Quantity);
}
