using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using QahwetElBah.Controllers;
using QahwetElBah.Helpers;
using QahwetElBah.Models;
using QahwetElBah.Tests.Helpers;
using QahwetElBah.ViewModels;

namespace QahwetElBah.Tests;

public sealed class BindingTests : IDisposable
{
    private readonly TestEnvironment _env = new();
    private readonly FakePartialRenderer _renderer = new();

    [Fact]
    public async Task Cart_AjaxAdd_ReturnsAuthoritativeSummaryAndRenderedLines()
    {
        var item = _env.AddMenuItem(price: 1234.5m);
        _env.HttpContext.Request.Headers["X-Requested-With"] = "XMLHttpRequest";
        var controller = new CartController(_env.Cart, _renderer).WithContext(_env.HttpContext);

        var result = await controller.Add(item.Id);

        var data = JsonSerializer.SerializeToElement(result.Should().BeOfType<JsonResult>().Subject.Value);
        data.GetProperty("ok").GetBoolean().Should().BeTrue();
        data.GetProperty("count").GetInt32().Should().Be(1);
        data.GetProperty("total").GetDecimal().Should().Be(1234.5m);
        data.GetProperty("linesHtml").GetString().Should().Contain("Rendered partial");
        data.GetProperty("toast").GetString().Should().StartWith("success|");
        _renderer.LastModel.Should().BeAssignableTo<IReadOnlyList<CartLine>>().Which.Single().MenuItemId.Should().Be(item.Id);
    }

    [Fact]
    public async Task Cart_AjaxUnavailableItem_ReturnsErrorAndKeepsCurrentCart()
    {
        var tea = _env.AddMenuItem();
        var unavailable = _env.AddMenuItem("خلصان", available: false);
        await _env.Cart.AddItemAsync(tea.Id);
        _env.HttpContext.Request.Headers["X-Requested-With"] = "XMLHttpRequest";
        var controller = new CartController(_env.Cart, _renderer).WithContext(_env.HttpContext);

        var result = await controller.Add(unavailable.Id);

        var data = JsonSerializer.SerializeToElement(((JsonResult)result).Value);
        data.GetProperty("ok").GetBoolean().Should().BeFalse();
        data.GetProperty("count").GetInt32().Should().Be(1);
        data.GetProperty("toast").GetString().Should().StartWith("error|");
        _env.Cart.GetItems().Should().ContainSingle().Which.MenuItemId.Should().Be(tea.Id);
    }

    [Theory]
    [InlineData("https://example.com")]
    [InlineData("//example.com")]
    [InlineData("/\\example.com")]
    public async Task Cart_ExternalReturnUrl_RedirectsToLocalCart(string returnUrl)
    {
        var tea = _env.AddMenuItem();
        var controller = new CartController(_env.Cart, _renderer).WithContext(_env.HttpContext);

        var result = await controller.Add(tea.Id, returnUrl);

        result.Should().BeOfType<RedirectToActionResult>().Which.ActionName.Should().Be("Index");
        controller.TempData["Toast"].Should().BeOfType<string>().Which.Should().StartWith("success|");
    }

    [Fact]
    public async Task Cart_LocalReturnUrl_PreservesQueryAndAnchor()
    {
        var tea = _env.AddMenuItem();
        var controller = new CartController(_env.Cart, _renderer).WithContext(_env.HttpContext);

        var result = await controller.Add(tea.Id, "/?range=week#menu-section");

        result.Should().BeOfType<LocalRedirectResult>().Which.Url.Should().Be("/?range=week#menu-section");
    }

    [Fact]
    public async Task Checkout_InvalidInput_RedirectsAndRestoresInputAndErrorsWithoutLosingCart()
    {
        var tea = _env.AddMenuItem();
        await _env.Cart.AddItemAsync(tea.Id);
        var controller = new OrderController(_env.Orders).WithContext(_env.HttpContext);
        controller.ModelState.AddModelError("TableNumber", "اكتب رقم الترابيزة");

        var result = await controller.Create(new CheckoutInput { CustomerName = "منى" });
        var cartController = new CartController(_env.Cart, _renderer).WithContext(_env.HttpContext);
        cartController.TempData = controller.TempData;
        var cartResult = (ViewResult)cartController.Index();

        result.Should().BeOfType<RedirectToActionResult>().Which.ControllerName.Should().Be("Cart");
        var model = cartResult.Model.Should().BeOfType<CartViewModel>().Subject;
        model.Checkout.CustomerName.Should().Be("منى");
        model.Lines.Should().ContainSingle();
        cartController.ModelState["TableNumber"]!.Errors.Single().ErrorMessage.Should().Be("اكتب رقم الترابيزة");
        _env.Db.Orders.Should().BeEmpty();
    }

    [Theory]
    [InlineData(false, null, false)]
    [InlineData(false, 7, true)]
    [InlineData(true, null, true)]
    public void Checkout_TableValidation_RequiresTableOnlyForDineIn(bool takeaway, int? table, bool valid)
    {
        var input = new CheckoutInput { CustomerName = "أحمد", IsTakeaway = takeaway, TableNumber = table };
        Validator.TryValidateObject(input, new ValidationContext(input), [], true).Should().Be(valid);
    }

    [Theory]
    [InlineData(60, true)]
    [InlineData(61, false)]
    public async Task Checkout_NameBoundary_IsConsistentInInputAndService(int length, bool valid)
    {
        var tea = _env.AddMenuItem();
        await _env.Cart.AddItemAsync(tea.Id);
        var input = new CheckoutInput { CustomerName = new string('س', length), IsTakeaway = true };
        Validator.TryValidateObject(input, new ValidationContext(input), [], true).Should().Be(valid);
        if (valid)
            (await _env.Orders.CreateOrderAsync(input)).CustomerName.Should().HaveLength(60);
        else
        {
            var act = () => _env.Orders.CreateOrderAsync(input);
            await act.Should().ThrowAsync<InvalidOperationException>();
            _env.Db.Orders.Should().BeEmpty();
        }
    }

    [Fact]
    public async Task Staff_AdvanceCannotPayServedOrder_CloseBillRemovesItAndReturnsCounts()
    {
        var order = _env.AddOrder(_env.Clock.Now.UtcDateTime, OrderStatus.Served);
        _env.HttpContext.Request.Headers["X-Requested-With"] = "XMLHttpRequest";
        var controller = new StaffController(_env.Orders, _env.Reports, new ConfigurationBuilder().Build(), _renderer)
            .WithContext(_env.HttpContext);

        var rejected = (JsonResult)await controller.Advance(order.Id, OrderStatus.Served);
        JsonSerializer.SerializeToElement(rejected.Value).GetProperty("ok").GetBoolean().Should().BeFalse();
        (await _env.Orders.GetOrderAsync(order.Id))!.Status.Should().Be(OrderStatus.Served);
        var closed = (JsonResult)await controller.CloseBill(order.Id);
        var data = JsonSerializer.SerializeToElement(closed.Value);

        data.GetProperty("ok").GetBoolean().Should().BeTrue();
        data.GetProperty("status").GetString().Should().Be("Paid");
        data.GetProperty("cardHtml").GetString().Should().BeEmpty();
        data.GetProperty("counts").GetProperty("Served").GetInt32().Should().Be(0);
        (await _env.Orders.GetOrderAsync(order.Id))!.Status.Should().Be(OrderStatus.Paid);
    }

    [Fact]
    public async Task TopFive_RevenueUsesHistoricalUnitPricesAndSameDateFilterAsQuantities()
    {
        var tea = _env.AddMenuItem(price: 99m);
        _env.AddOrder(_env.Clock.Now.UtcDateTime, OrderStatus.New, (tea, 2, 12.5m));
        _env.AddOrder(_env.Clock.Now.UtcDateTime, OrderStatus.Paid, (tea, 1, 10m));
        _env.AddOrder(_env.Clock.Now.AddDays(-10).UtcDateTime, OrderStatus.Paid, (tea, 10, 20m));

        var today = (await _env.Reports.GetTopSellersAsync(ReportPeriod.Today)).Single();

        today.Quantity.Should().Be(3);
        today.Revenue.Should().Be(35m);
        (await _env.Reports.GetTodaySalesAsync()).Should().Be(new DailySales(10m, 1));
    }

    [Fact]
    public void Display_MoneyUsesWesternDigitsAndTimeAgoUsesInjectedClock()
    {
        var text = new DisplayText(_env.Clock);
        text.Money(1234.5m).Should().Be("1,234.5 ج.م");
        text.TimeAgoArabic(_env.Clock.Now.UtcDateTime.AddMinutes(-9)).Should().Be("من 9 دقايق");
        OrderStatus.Preparing.ToArabic().Should().Be("بيتحضّر");
    }

    public void Dispose() => _env.Dispose();
}
