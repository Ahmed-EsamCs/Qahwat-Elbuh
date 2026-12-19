namespace QahwetElBah.ViewModels;

public enum ReportPeriod
{
    Today,
    ThisWeek,
    AllTime
}

public record TopSeller(int MenuItemId, string Name, int Quantity)
{
    public decimal Revenue { get; init; }
}
public record DailySales(decimal Revenue, int OrderCount);

public record TodayViewModel(DailySales Sales, IReadOnlyList<TopSeller> TopSellers)
{
    public decimal AverageBill => Sales.OrderCount == 0 ? 0 : Sales.Revenue / Sales.OrderCount;
}
