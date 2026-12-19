using QahwetElBah.ViewModels;

namespace QahwetElBah.Services;

public interface IReportService
{
    Task<IReadOnlyList<TopSeller>> GetTopSellersAsync(ReportPeriod period, int limit = 5, CancellationToken cancellationToken = default);
    Task<DailySales> GetTodaySalesAsync(CancellationToken cancellationToken = default);
}
