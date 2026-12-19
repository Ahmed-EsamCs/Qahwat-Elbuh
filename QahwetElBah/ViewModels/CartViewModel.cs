namespace QahwetElBah.ViewModels;

public class CartViewModel
{
    public IReadOnlyList<CartLine> Lines { get; init; } = [];
    public CheckoutInput Checkout { get; set; } = new();
    public decimal Total => Lines.Sum(x => x.LineTotal);
}
