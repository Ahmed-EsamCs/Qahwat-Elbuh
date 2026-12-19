using FluentAssertions;
using QahwetElBah.Services;
using QahwetElBah.Tests.Helpers;
using Microsoft.AspNetCore.Http;

namespace QahwetElBah.Tests;

public sealed class CartServiceTests : IDisposable
{
    private readonly TestEnvironment _env = new();

    [Fact]
    public async Task AddItem_NewItem_CreatesLineWithQuantityOne()
    {
        // Arrange
        var item = _env.AddMenuItem();

        // Act
        await _env.Cart.AddItemAsync(item.Id);

        // Assert
        _env.Cart.GetItems().Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            MenuItemId = item.Id, item.Name, UnitPrice = item.Price, Quantity = 1
        });
    }

    [Fact]
    public async Task AddItem_SameItemTwice_IncreasesQuantity()
    {
        // Arrange
        var item = _env.AddMenuItem();
        await _env.Cart.AddItemAsync(item.Id);

        // Act
        await _env.Cart.AddItemAsync(item.Id);

        // Assert
        _env.Cart.GetItems().Should().ContainSingle().Which.Quantity.Should().Be(2);
    }

    [Fact]
    public async Task DecreaseItem_QuantityBecomesZero_RemovesLine()
    {
        // Arrange
        var item = _env.AddMenuItem();
        await _env.Cart.AddItemAsync(item.Id);

        // Act
        _env.Cart.DecreaseItem(item.Id);

        // Assert
        _env.Cart.GetItems().Should().BeEmpty();
    }

    [Fact]
    public async Task DecreaseItem_QuantityAboveOne_DecreasesQuantity()
    {
        // Arrange
        var item = _env.AddMenuItem();
        await _env.Cart.AddItemAsync(item.Id);
        await _env.Cart.AddItemAsync(item.Id);

        // Act
        _env.Cart.DecreaseItem(item.Id);

        // Assert
        _env.Cart.GetItems().Should().ContainSingle().Which.Quantity.Should().Be(1);
    }

    [Fact]
    public async Task RemoveItem_ExistingItem_DeletesOnlyThatLine()
    {
        // Arrange
        var tea = _env.AddMenuItem();
        var coffee = _env.AddMenuItem("قهوة تركي", 25m);
        await _env.Cart.AddItemAsync(tea.Id);
        await _env.Cart.AddItemAsync(coffee.Id);

        // Act
        _env.Cart.RemoveItem(tea.Id);

        // Assert
        _env.Cart.GetItems().Should().ContainSingle().Which.MenuItemId.Should().Be(coffee.Id);
    }

    [Fact]
    public async Task Clear_PopulatedCart_EmptiesCart()
    {
        // Arrange
        var item = _env.AddMenuItem();
        await _env.Cart.AddItemAsync(item.Id);

        // Act
        _env.Cart.Clear();

        // Assert
        _env.Cart.GetItems().Should().BeEmpty();
        _env.Cart.GetTotal().Should().Be(0m);
    }

    [Fact]
    public async Task GetTotal_MultipleLines_SumsPriceTimesQuantity()
    {
        // Arrange
        var tea = _env.AddMenuItem(price: 15.5m);
        var coffee = _env.AddMenuItem("قهوة تركي", 25.25m);
        await _env.Cart.AddItemAsync(tea.Id);
        await _env.Cart.AddItemAsync(tea.Id);
        await _env.Cart.AddItemAsync(coffee.Id);

        // Act
        var total = _env.Cart.GetTotal();

        // Assert
        total.Should().Be(56.25m);
    }

    [Fact]
    public async Task GetItems_NewServiceInstance_RestoresCartFromSession()
    {
        // Arrange
        var item = _env.AddMenuItem();
        await _env.Cart.AddItemAsync(item.Id);
        var nextRequestCart = new CartService(new HttpContextAccessor { HttpContext = _env.HttpContext }, _env.Db);

        // Act
        var lines = nextRequestCart.GetItems();

        // Assert
        lines.Should().ContainSingle().Which.MenuItemId.Should().Be(item.Id);
    }

    [Fact]
    public async Task AddItem_UnavailableItem_RejectsItem()
    {
        // Arrange
        var item = _env.AddMenuItem(available: false);

        // Act
        var act = () => _env.Cart.AddItemAsync(item.Id);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        _env.Cart.GetItems().Should().BeEmpty();
    }

    public void Dispose() => _env.Dispose();
}
