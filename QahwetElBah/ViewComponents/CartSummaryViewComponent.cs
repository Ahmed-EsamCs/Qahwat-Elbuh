using Microsoft.AspNetCore.Mvc;
using QahwetElBah.Services;
using QahwetElBah.ViewModels;

namespace QahwetElBah.ViewComponents;

public class CartSummaryViewComponent(ICartService cart) : ViewComponent
{
    public IViewComponentResult Invoke(string placement = "header") =>
        View(new CartSummaryModel(cart.GetItems(), placement));
}
