using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using QahwetElBah.Models;
using QahwetElBah.Tests.Helpers;
using QahwetElBah.ViewModels;

namespace QahwetElBah.Tests;

public sealed class OrderServiceTests : IDisposable
{
    private readonly TestEnvironment _env = new();
    private static CheckoutInput TableOrder() => new() { CustomerName = "أحمد", TableNumber = 3 };

    [Fact]
    public async Task CreateOrder_ValidCart_SavesNewOrderAndCopiesCurrentMenuPrice()
    {
        // Arrange
        var item = _env.AddMenuItem(price: 15m);
        await _env.Cart.AddItemAsync(item.Id);
        item.Price = 22.5m;
        await _env.Db.SaveChangesAsync();

        // Act
        var order = await _env.Orders.CreateOrderAsync(TableOrder());

        // Assert
        var saved = await _env.Db.Orders.Include(x => x.Items).SingleAsync();
        saved.Id.Should().Be(order.Id);
        saved.Status.Should().Be(OrderStatus.New);
        saved.CustomerName.Should().Be("أحمد");
        saved.TableNumber.Should().Be(3);
        saved.CreatedAt.Should().Be(_env.Clock.Now.UtcDateTime);
        saved.Items.Should().ContainSingle().Which.UnitPrice.Should().Be(22.5m);
        _env.Cart.GetItems().Should().BeEmpty();
    }

    [Fact]
    public async Task CreateOrder_EmptyCart_RejectsOrder()
    {
        // Arrange
        var input = TableOrder();

        // Act
        var act = () => _env.Orders.CreateOrderAsync(input);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        _env.Db.Orders.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1000)]
    public async Task CreateOrder_DineInWithoutValidTable_RejectsOrder(int? tableNumber)
    {
        // Arrange
        var item = _env.AddMenuItem();
        await _env.Cart.AddItemAsync(item.Id);
        var input = new CheckoutInput { CustomerName = "أحمد", TableNumber = tableNumber };

        // Act
        var act = () => _env.Orders.CreateOrderAsync(input);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        _env.Db.Orders.Should().BeEmpty();
        _env.Cart.GetItems().Should().ContainSingle();
    }

    [Fact]
    public async Task CreateOrder_TakeawayWithoutTable_SavesOrder()
    {
        // Arrange
        var item = _env.AddMenuItem();
        await _env.Cart.AddItemAsync(item.Id);
        var input = new CheckoutInput { CustomerName = " أحمد ", IsTakeaway = true };

        // Act
        var order = await _env.Orders.CreateOrderAsync(input);

        // Assert
        order.IsTakeaway.Should().BeTrue();
        order.TableNumber.Should().BeNull();
        order.CustomerName.Should().Be("أحمد");
    }

    [Fact]
    public async Task CreateOrder_ItemBecameUnavailable_RejectsOrderAndKeepsCart()
    {
        // Arrange
        var item = _env.AddMenuItem();
        await _env.Cart.AddItemAsync(item.Id);
        item.IsAvailable = false;
        await _env.Db.SaveChangesAsync();

        // Act
        var act = () => _env.Orders.CreateOrderAsync(TableOrder());

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        _env.Db.Orders.Should().BeEmpty();
        _env.Cart.GetItems().Should().ContainSingle();
    }

    [Fact]
    public async Task AdvanceStatus_NewOrder_MovesThroughEveryStatusInOrder()
    {
        // Arrange
        var order = _env.AddOrder(_env.Clock.Now.UtcDateTime, OrderStatus.New);
        var actualStatuses = new List<OrderStatus> { order.Status };

        // Act
        foreach (var expected in new[] { OrderStatus.New, OrderStatus.Preparing, OrderStatus.Served })
        {
            await _env.Orders.AdvanceStatusAsync(order.Id, expected);
            actualStatuses.Add((await _env.Orders.GetOrderAsync(order.Id))!.Status);
        }

        // Assert
        actualStatuses.Should().Equal(OrderStatus.New, OrderStatus.Preparing, OrderStatus.Served, OrderStatus.Paid);
    }

    [Fact]
    public async Task AdvanceStatus_PaidOrder_RejectsAdvance()
    {
        // Arrange
        var order = _env.AddOrder(_env.Clock.Now.UtcDateTime, OrderStatus.Paid);

        // Act
        var act = () => _env.Orders.AdvanceStatusAsync(order.Id, OrderStatus.Paid);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        (await _env.Orders.GetOrderAsync(order.Id))!.Status.Should().Be(OrderStatus.Paid);
    }

    [Fact]
    public async Task AdvanceStatus_AttemptToSkipStatuses_RejectsAdvance()
    {
        // Arrange
        var order = _env.AddOrder(_env.Clock.Now.UtcDateTime, OrderStatus.New);

        // Act
        var act = () => _env.Orders.AdvanceStatusAsync(order.Id, OrderStatus.Served);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        (await _env.Orders.GetOrderAsync(order.Id))!.Status.Should().Be(OrderStatus.New);
    }

    [Fact]
    public async Task AdvanceStatus_StaleButton_RejectsGoingBackOrAdvancingAgain()
    {
        // Arrange
        var order = _env.AddOrder(_env.Clock.Now.UtcDateTime, OrderStatus.Preparing);

        // Act
        var act = () => _env.Orders.AdvanceStatusAsync(order.Id, OrderStatus.New);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        (await _env.Orders.GetOrderAsync(order.Id))!.Status.Should().Be(OrderStatus.Preparing);
    }

    [Theory]
    [InlineData(OrderStatus.New)]
    [InlineData(OrderStatus.Preparing)]
    public async Task CloseBill_OrderNotServed_RejectsPayment(OrderStatus status)
    {
        // Arrange
        var order = _env.AddOrder(_env.Clock.Now.UtcDateTime, status);

        // Act
        var act = () => _env.Orders.CloseBillAsync(order.Id);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        (await _env.Orders.GetOrderAsync(order.Id))!.Status.Should().Be(status);
    }

    [Fact]
    public async Task CloseBill_ServedOrder_MarksOrderPaid()
    {
        // Arrange
        var order = _env.AddOrder(_env.Clock.Now.UtcDateTime, OrderStatus.Served);

        // Act
        await _env.Orders.CloseBillAsync(order.Id);

        // Assert
        (await _env.Orders.GetOrderAsync(order.Id))!.Status.Should().Be(OrderStatus.Paid);
    }

    [Fact]
    public void CalculateTotal_MultipleItems_ReturnsSumOfLineTotals()
    {
        // Arrange
        var tea = _env.AddMenuItem();
        var coffee = _env.AddMenuItem("قهوة تركي", 25m);
        var order = _env.AddOrder(_env.Clock.Now.UtcDateTime, OrderStatus.New,
            (tea, 2, 15.5m), (coffee, 3, 12.25m));

        // Act
        var total = _env.Orders.CalculateTotal(order);

        // Assert
        total.Should().Be(67.75m);
    }

    [Fact]
    public async Task CalculateTotal_MenuPriceChanges_ExistingOrderTotalDoesNotChange()
    {
        // Arrange
        var item = _env.AddMenuItem(price: 15m);
        await _env.Cart.AddItemAsync(item.Id);
        await _env.Cart.AddItemAsync(item.Id);
        var order = await _env.Orders.CreateOrderAsync(TableOrder());

        // Act
        item.Price = 100m;
        await _env.Db.SaveChangesAsync();
        _env.Db.ChangeTracker.Clear();
        var reloaded = await _env.Orders.GetOrderAsync(order.Id);
        var total = _env.Orders.CalculateTotal(reloaded!);

        // Assert
        total.Should().Be(30m);
        reloaded!.Items.Single().UnitPrice.Should().Be(15m);
        reloaded.Items.Single().MenuItem.Price.Should().Be(100m);
    }

    public void Dispose() => _env.Dispose();
}
