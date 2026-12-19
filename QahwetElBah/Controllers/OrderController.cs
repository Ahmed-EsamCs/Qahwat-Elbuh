using Microsoft.AspNetCore.Mvc;
using QahwetElBah.Helpers;
using QahwetElBah.Services;
using QahwetElBah.ViewModels;

namespace QahwetElBah.Controllers;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class OrderController(IOrderService orders) : Controller
{
    private const string LastOrderKey = "QahwetElBah.LastOrderId";

    [HttpPost]
    public async Task<IActionResult> Create(CheckoutInput input, CancellationToken cancellationToken = default)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var order = await orders.CreateOrderAsync(input, cancellationToken);
                HttpContext.Session.SetInt32(LastOrderKey, order.Id);
                return RedirectToAction(nameof(Confirm), new { id = order.Id });
            }
            catch (InvalidOperationException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
            }
        }

        CheckoutFormState.Save(TempData, input, ModelState);
        TempData["Toast"] = "error|معلش، راجع بيانات الطلب وجرب تاني.";
        return RedirectToAction("Index", "Cart");
    }

    public async Task<IActionResult> Confirm(int id, CancellationToken cancellationToken = default)
    {
        if (HttpContext.Session.GetInt32(LastOrderKey) != id)
            return NotFound();

        var order = await orders.GetOrderAsync(id, cancellationToken);
        return order is null ? NotFound() : View(order);
    }
}
