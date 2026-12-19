using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QahwetElBah.Data;
using QahwetElBah.Services;
using QahwetElBah.ViewModels;

namespace QahwetElBah.Controllers;

public class HomeController(QahwetElBahDbContext db, IReportService reports) : Controller
{
    public async Task<IActionResult> Index(string range = "today", CancellationToken cancellationToken = default)
    {
        var period = (range ?? "today").ToLowerInvariant() switch
        {
            "week" => ReportPeriod.ThisWeek,
            "all" => ReportPeriod.AllTime,
            _ => ReportPeriod.Today
        };

        return View(new HomeViewModel
        {
            Categories = await db.Categories.AsNoTracking().Include(x => x.MenuItems)
                .OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToListAsync(cancellationToken),
            TopSellers = await reports.GetTopSellersAsync(period, 3, cancellationToken),
            Period = period
        });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult StatusCodePage(int code)
    {
        Response.StatusCode = code;
        return code == 404 ? View("NotFound") : View("Error");
    }
}
