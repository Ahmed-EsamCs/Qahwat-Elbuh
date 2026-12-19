using QahwetElBah.Models;

namespace QahwetElBah.ViewModels;

public class HomeViewModel
{
    public IReadOnlyList<Category> Categories { get; init; } = [];
    public IReadOnlyList<TopSeller> TopSellers { get; init; } = [];
    public ReportPeriod Period { get; init; }
}
