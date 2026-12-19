using QahwetElBah.ViewModels;

namespace QahwetElBah.Services;

public interface ICartService
{
    IReadOnlyList<CartLine> GetItems();
    Task AddItemAsync(int menuItemId, CancellationToken cancellationToken = default);
    void DecreaseItem(int menuItemId);
    void RemoveItem(int menuItemId);
    void Clear();
    decimal GetTotal();
}
