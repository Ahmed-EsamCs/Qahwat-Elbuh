using Microsoft.AspNetCore.Mvc;
using QahwetElBah.Helpers;
using QahwetElBah.Services;
using QahwetElBah.ViewModels;

namespace QahwetElBah.Controllers;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class CartController(ICartService cart, IPartialRenderer renderer) : Controller
{
    public IActionResult Index() => View(new CartViewModel
    {
        Lines = cart.GetItems(),
        Checkout = CheckoutFormState.Restore(TempData, ModelState)
    });

    [HttpPost]
    public Task<IActionResult> Add(int itemId, string? returnUrl = null, CancellationToken cancellationToken = default) =>
        AddItem(itemId, returnUrl, cancellationToken);

    [HttpPost]
    public Task<IActionResult> Increase(int itemId, string? returnUrl = null, CancellationToken cancellationToken = default) =>
        AddItem(itemId, returnUrl, cancellationToken);

    private async Task<IActionResult> AddItem(int itemId, string? returnUrl, CancellationToken cancellationToken)
    {
        try
        {
            await cart.AddItemAsync(itemId, cancellationToken);
            return await Result(true, "اتضاف لطلباتك يا ريّس", returnUrl);
        }
        catch (InvalidOperationException exception)
        {
            return await Result(false, exception.Message, returnUrl);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Decrease(int itemId, string? returnUrl = null)
    {
        cart.DecreaseItem(itemId);
        return await Result(true, "الكمية اتعدّلت", returnUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int itemId, string? returnUrl = null)
    {
        cart.RemoveItem(itemId);
        return await Result(true, "الصنف اتشال من طلباتك", returnUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Clear(string? returnUrl = null)
    {
        cart.Clear();
        return await Result(true, "الطلبات اتفضّت", returnUrl);
    }

    private async Task<IActionResult> Result(bool ok, string message, string? returnUrl)
    {
        var toast = $"{(ok ? "success" : "error")}|{message}";
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            var lines = cart.GetItems();
            return Json(new
            {
                ok,
                count = lines.Sum(x => x.Quantity),
                total = lines.Sum(x => x.LineTotal),
                linesHtml = await renderer.RenderAsync(ControllerContext, "~/Views/Shared/_CartLines.cshtml", lines),
                toast
            });
        }

        TempData["Toast"] = toast;
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction(nameof(Index));
    }
}
