using Microsoft.EntityFrameworkCore;
using QahwetElBah.Data;
using QahwetElBah.Models;
using QahwetElBah.ViewModels;

namespace QahwetElBah.Services;

public class ReportService(QahwetElBahDbContext db, TimeProvider clock) : IReportService
{
    public static TimeZoneInfo ShopTimeZone { get; } = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");

    public async Task<IReadOnlyList<TopSeller>> GetTopSellersAsync(
        ReportPeriod period, int limit = 5, CancellationToken cancellationToken = default)
    {
        if (limit <= 0)
            return [];

        var orders = db.Orders.AsNoTracking().AsQueryable();
        if (period != ReportPeriod.AllTime)
        {
            var (start, end) = GetUtcRange(period);
            orders = orders.Where(x => x.CreatedAt >= start && x.CreatedAt < end);
        }

        // SUM(int) runs in SQLite; every status counts as an ordered item.
        var leaders = await db.OrderItems.AsNoTracking()
            .Where(x => orders.Any(o => o.Id == x.OrderId))
            .GroupBy(x => new { x.MenuItemId, x.MenuItem.Name })
            .Select(g => new { g.Key.MenuItemId, g.Key.Name, Quantity = g.Sum(x => x.Quantity) })
            .OrderByDescending(x => x.Quantity).ThenBy(x => x.MenuItemId)
            .Take(Math.Min(limit, 10)).ToListAsync(cancellationToken);

        var ids = leaders.Select(x => x.MenuItemId).ToArray();
        var lines = await db.OrderItems.AsNoTracking()
            .Where(x => ids.Contains(x.MenuItemId) && orders.Any(o => o.Id == x.OrderId))
            .Select(x => new { x.MenuItemId, x.UnitPrice, x.Quantity }).ToListAsync(cancellationToken);
        var values = lines.GroupBy(x => x.MenuItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.UnitPrice * x.Quantity));

        return leaders.Select(x => new TopSeller(x.MenuItemId, x.Name, x.Quantity)
        {
            Revenue = values.GetValueOrDefault(x.MenuItemId)
        }).ToArray();
    }

    public async Task<DailySales> GetTodaySalesAsync(CancellationToken cancellationToken = default)
    {
        var (start, end) = GetUtcRange(ReportPeriod.Today);
        var orders = await db.Orders.AsNoTracking().Include(x => x.Items)
            .Where(x => x.Status == OrderStatus.Paid && x.CreatedAt >= start && x.CreatedAt < end)
            .ToListAsync(cancellationToken);

        // SQLite cannot SUM decimal directly; sum materialized prices in .NET as decimals.
        return new DailySales(orders.Sum(x => x.Items.Sum(i => i.UnitPrice * i.Quantity)), orders.Count);
    }

    private (DateTime Start, DateTime End) GetUtcRange(ReportPeriod period)
    {
        var today = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), ShopTimeZone).Date;
        var start = today;
        var end = today.AddDays(1);
        if (period == ReportPeriod.ThisWeek)
        {
            // The shop's week starts on Saturday, in Egyptian local time.
            var daysSinceSaturday = ((int)today.DayOfWeek + 1) % 7;
            start = today.AddDays(-daysSinceSaturday);
            end = start.AddDays(7);
        }

        return (ToUtcDayStart(start), ToUtcDayStart(end));
    }

    private static DateTime ToUtcDayStart(DateTime localDate)
    {
        // Egypt's spring clock change skips midnight; that day begins at 01:00.
        if (ShopTimeZone.IsInvalidTime(localDate))
            localDate = localDate.AddHours(1);
        return TimeZoneInfo.ConvertTimeToUtc(localDate, ShopTimeZone);
    }
}
