using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using QahwetElBah.Data;
using QahwetElBah.ViewModels;

namespace QahwetElBah.Services;

public class CartService(IHttpContextAccessor httpContextAccessor, QahwetElBahDbContext db) : ICartService
{
    private const string CartKey = "QahwetElBah.Cart";
    private ISession Session => httpContextAccessor.HttpContext?.Session
        ?? throw new InvalidOperationException("السيشن مش متاح دلوقتي.");

    public IReadOnlyList<CartLine> GetItems() => ReadCart();

    public async Task AddItemAsync(int menuItemId, CancellationToken cancellationToken = default)
    {
        var item = await db.MenuItems.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == menuItemId, cancellationToken);
        if (item is null || !item.IsAvailable)
            throw new InvalidOperationException("الصنف ده مش متاح دلوقتي يا غالي.");

        var cart = ReadCart();
        var line = cart.SingleOrDefault(x => x.MenuItemId == menuItemId);
        if (line is null)
        {
            cart.Add(new CartLine { MenuItemId = item.Id, Name = item.Name, UnitPrice = item.Price, Quantity = 1 });
        }
        else
        {
            if (line.Quantity >= 99)
                throw new InvalidOperationException("آخرنا ٩٩ من نفس الصنف في الطلب.");
            line.Quantity++;
            line.UnitPrice = item.Price;
        }

        SaveCart(cart);
    }

    public void DecreaseItem(int menuItemId)
    {
        var cart = ReadCart();
        var line = cart.SingleOrDefault(x => x.MenuItemId == menuItemId);
        if (line is null)
            return;

        if (--line.Quantity <= 0)
            cart.Remove(line);
        SaveCart(cart);
    }

    public void RemoveItem(int menuItemId)
    {
        var cart = ReadCart();
        cart.RemoveAll(x => x.MenuItemId == menuItemId);
        SaveCart(cart);
    }

    public void Clear() => Session.Remove(CartKey);
    public decimal GetTotal() => ReadCart().Sum(x => x.LineTotal);

    private List<CartLine> ReadCart()
    {
        var json = Session.GetString(CartKey);
        return json is null ? [] : JsonSerializer.Deserialize<List<CartLine>>(json) ?? [];
    }

    private void SaveCart(List<CartLine> cart) => Session.SetString(CartKey, JsonSerializer.Serialize(cart));
}
