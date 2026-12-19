using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QahwetElBah.Filters;
using QahwetElBah.Models;
using QahwetElBah.Services;
using QahwetElBah.ViewModels;

namespace QahwetElBah.Controllers;

[ServiceFilter(typeof(StaffPinFilter))]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class StaffController(IOrderService orders, IReportService reports, IConfiguration configuration,
    IPartialRenderer renderer) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login()
    {
        if (TempData["Login.Error"] is string error)
            ModelState.AddModelError(string.Empty, error);
        return View(new StaffLoginInput());
    }

    [AllowAnonymous]
    [HttpPost]
    public IActionResult Login(StaffLoginInput input)
    {
        if (ModelState.IsValid && !string.IsNullOrEmpty(configuration["StaffPin"]) && input.Pin == configuration["StaffPin"])
        {
            HttpContext.Session.SetString(StaffPinFilter.SessionKey, "true");
            return RedirectToAction(nameof(Orders));
        }

        ModelState.AddModelError(string.Empty, "رقم الدخول مش صح يا ريّس، جرّب تاني.");
        TempData["Login.Error"] = "رقم الدخول مش صح يا ريّس، جرّب تاني.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    public IActionResult Logout()
    {
        HttpContext.Session.Remove(StaffPinFilter.SessionKey);
        return RedirectToAction(nameof(Login));
    }

    public async Task<IActionResult> Orders(CancellationToken cancellationToken = default) =>
        View(await orders.GetActiveOrdersAsync(cancellationToken));

    public async Task<IActionResult> Bill(int id, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetOrderAsync(id, cancellationToken);
        return order is null ? NotFound() : View(order);
    }

    [HttpPost]
    public async Task<IActionResult> Advance(int id, OrderStatus expectedStatus, CancellationToken cancellationToken = default)
    {
        var ok = true;
        var message = "حالة الطلب اتغيّرت";
        try
        {
            if (!ModelState.IsValid || expectedStatus is not (OrderStatus.New or OrderStatus.Preparing))
                throw new InvalidOperationException("اقفل حساب الطلب المتسلّم من زر اقفل الحساب.");
            await orders.AdvanceStatusAsync(id, expectedStatus, cancellationToken);
        }
        catch (InvalidOperationException exception)
        {
            ok = false;
            message = exception.Message;
        }

        return await MutationResult(id, ok, message, toBill: false, cancellationToken);
    }

    [HttpPost]
    public async Task<IActionResult> CloseBill(int id, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        var ok = true;
        var message = "الحساب اتقفل واتدفع كاش، تسلم يا غالي.";
        try
        {
            await orders.CloseBillAsync(id, cancellationToken);
        }
        catch (InvalidOperationException exception)
        {
            ok = false;
            message = exception.Message;
        }

        if (Request.Headers["X-Requested-With"] != "XMLHttpRequest" && Url.IsLocalUrl(returnUrl))
        {
            TempData["Toast"] = $"{(ok ? "success" : "error")}|{message}";
            return LocalRedirect(returnUrl!);
        }
        return await MutationResult(id, ok, message, toBill: true, cancellationToken);
    }

    private async Task<IActionResult> MutationResult(int id, bool ok, string message, bool toBill,
        CancellationToken cancellationToken)
    {
        var toast = $"{(ok ? "success" : "error")}|{message}";
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            var order = await orders.GetOrderAsync(id, cancellationToken);
            var active = await orders.GetActiveOrdersAsync(cancellationToken);
            return Json(new
            {
                ok, id, status = order?.Status.ToString(),
                cardHtml = order is null || order.Status == OrderStatus.Paid ? "" :
                    await renderer.RenderAsync(ControllerContext, "~/Views/Shared/_OrderCard.cshtml", order),
                counts = new Dictionary<string, int>
                {
                    ["New"] = active.Count(x => x.Status == OrderStatus.New),
                    ["Preparing"] = active.Count(x => x.Status == OrderStatus.Preparing),
                    ["Served"] = active.Count(x => x.Status == OrderStatus.Served)
                },
                toast
            });
        }

        TempData["Toast"] = toast;
        return toBill ? RedirectToAction(nameof(Bill), new { id }) : RedirectToAction(nameof(Orders));
    }

    public async Task<IActionResult> Today(CancellationToken cancellationToken = default) => View(new TodayViewModel(
        await reports.GetTodaySalesAsync(cancellationToken),
        await reports.GetTopSellersAsync(ReportPeriod.Today, 5, cancellationToken)));
}
