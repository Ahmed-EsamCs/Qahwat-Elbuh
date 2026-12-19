using QahwetElBah.Models;

namespace QahwetElBah.ViewModels;

public record SignModel(string Text, string Color = "navy", string Size = "small",
    string Tilt = "left", string CssClass = "", string? Role = null, string? HeadingId = null);

public record TopSellerCardModel(TopSeller Seller, MenuItem Item, int Rank);
public record TopFiveRowModel(TopSeller Seller, int Rank);
public record StatCardModel(string Label, decimal Value, string Suffix, string Note, bool IsMoney = false);
public record CartSummaryModel(IReadOnlyList<CartLine> Lines, string Placement)
{
    public int Count => Lines.Sum(x => x.Quantity);
    public decimal Total => Lines.Sum(x => x.LineTotal);
}
