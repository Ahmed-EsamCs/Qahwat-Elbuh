using FluentAssertions;
using QahwetElBah.Models;
using QahwetElBah.Tests.Helpers;
using QahwetElBah.ViewModels;

namespace QahwetElBah.Tests;

public sealed class ReportServiceTests : IDisposable
{
    private readonly TestEnvironment _env = new();

    [Fact]
    public async Task GetTopSellers_MultipleOrders_SortsByTotalQuantityDescending()
    {
        // Arrange
        var tea = _env.AddMenuItem();
        var coffee = _env.AddMenuItem("قهوة تركي", 25m);
        _env.AddOrder(_env.Clock.Now.UtcDateTime, OrderStatus.New, (tea, 2, 15m), (coffee, 3, 25m));
        _env.AddOrder(_env.Clock.Now.UtcDateTime, OrderStatus.Paid, (tea, 4, 15m));

        // Act
        var result = await _env.Reports.GetTopSellersAsync(ReportPeriod.AllTime);

        // Assert
        result.Select(x => x.MenuItemId).Should().Equal(tea.Id, coffee.Id);
        result.Select(x => x.Quantity).Should().Equal(6, 3);
    }

    [Theory]
    [InlineData(ReportPeriod.Today, 1)]
    [InlineData(ReportPeriod.ThisWeek, 2)]
    [InlineData(ReportPeriod.AllTime, 3)]
    public async Task GetTopSellers_DateFilter_IncludesOnlyOrdersInPeriod(ReportPeriod period, int expectedCount)
    {
        // Arrange
        var today = _env.AddMenuItem("شاي");
        var thisWeek = _env.AddMenuItem("قهوة");
        var older = _env.AddMenuItem("ينسون");
        _env.AddOrder(_env.Clock.Now.UtcDateTime, OrderStatus.New, (today, 2, 15m));
        _env.AddOrder(_env.Clock.Now.AddDays(-2).UtcDateTime, OrderStatus.Preparing, (thisWeek, 5, 15m));
        _env.AddOrder(_env.Clock.Now.AddDays(-10).UtcDateTime, OrderStatus.Paid, (older, 9, 15m));

        // Act
        var result = await _env.Reports.GetTopSellersAsync(period);

        // Assert
        result.Should().HaveCount(expectedCount);
        result.Select(x => x.Quantity).Should().Equal(period switch
        {
            ReportPeriod.Today => new[] { 2 },
            ReportPeriod.ThisWeek => new[] { 5, 2 },
            _ => new[] { 9, 5, 2 }
        });
    }

    [Fact]
    public async Task GetTopSellers_ThisWeek_StartsOnSaturdayInEgypt()
    {
        // Arrange: Wednesday 9 December; Saturday 5 December is the first day.
        var tea = _env.AddMenuItem();
        var saturday = new DateTime(2026, 12, 4, 22, 0, 0, DateTimeKind.Utc);
        _env.AddOrder(saturday.AddMinutes(-1), OrderStatus.New, (tea, 9, 15m));
        _env.AddOrder(saturday, OrderStatus.New, (tea, 2, 15m));

        // Act
        var result = await _env.Reports.GetTopSellersAsync(ReportPeriod.ThisWeek);

        // Assert
        result.Should().ContainSingle().Which.Quantity.Should().Be(2);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2, 2)]
    [InlineData(20, 10)]
    public async Task GetTopSellers_Limit_ReturnsAtMostRequestedNumberAndTen(int limit, int expectedCount)
    {
        // Arrange
        for (var i = 0; i < 12; i++)
        {
            var item = _env.AddMenuItem($"شاي {i}");
            _env.AddOrder(_env.Clock.Now.UtcDateTime, OrderStatus.New, (item, i + 1, 15m));
        }

        // Act
        var result = await _env.Reports.GetTopSellersAsync(ReportPeriod.AllTime, limit);

        // Assert
        result.Should().HaveCount(expectedCount);
        result.Should().BeInDescendingOrder(x => x.Quantity);
    }

    [Fact]
    public async Task GetTodaySales_MixedStatuses_CountsOnlyPaidOrdersFromToday()
    {
        // Arrange
        var item = _env.AddMenuItem();
        _env.AddOrder(_env.Clock.Now.UtcDateTime, OrderStatus.Paid, (item, 2, 15m));
        _env.AddOrder(_env.Clock.Now.UtcDateTime, OrderStatus.Paid, (item, 1, 12.5m));
        foreach (var status in new[] { OrderStatus.New, OrderStatus.Preparing, OrderStatus.Served })
            _env.AddOrder(_env.Clock.Now.UtcDateTime, status, (item, 10, 15m));

        // Act
        var result = await _env.Reports.GetTodaySalesAsync();

        // Assert
        result.Revenue.Should().Be(42.5m);
        result.OrderCount.Should().Be(2);
    }

    [Fact]
    public async Task GetTodaySales_YesterdayAndTomorrowPaidOrders_ExcludesOtherDates()
    {
        // Arrange
        var item = _env.AddMenuItem();
        _env.AddOrder(_env.Clock.Now.AddDays(-1).UtcDateTime, OrderStatus.Paid, (item, 10, 15m));
        _env.AddOrder(_env.Clock.Now.AddDays(1).UtcDateTime, OrderStatus.Paid, (item, 20, 15m));
        _env.AddOrder(_env.Clock.Now.UtcDateTime, OrderStatus.Paid, (item, 2, 15m));

        // Act
        var result = await _env.Reports.GetTodaySalesAsync();

        // Assert
        result.Revenue.Should().Be(30m);
        result.OrderCount.Should().Be(1);
    }

    [Fact]
    public async Task Reports_TodayFilter_UsesEgyptianMidnightRatherThanUtcMidnight()
    {
        // Arrange: 22:00 UTC on 8 December is midnight on 9 December in Egypt.
        var item = _env.AddMenuItem();
        var egyptMidnight = new DateTime(2026, 12, 8, 22, 0, 0, DateTimeKind.Utc);
        _env.AddOrder(egyptMidnight.AddMinutes(-1), OrderStatus.Paid, (item, 7, 15m));
        _env.AddOrder(egyptMidnight, OrderStatus.Paid, (item, 2, 15m));

        // Act
        var sales = await _env.Reports.GetTodaySalesAsync();
        var topSellers = await _env.Reports.GetTopSellersAsync(ReportPeriod.Today);

        // Assert
        sales.Revenue.Should().Be(30m);
        sales.OrderCount.Should().Be(1);
        topSellers.Should().ContainSingle().Which.Quantity.Should().Be(2);
    }

    [Fact]
    public async Task GetTodaySales_NoData_ReturnsZeroRevenueAndOrders()
    {
        // Arrange
        var reports = _env.Reports;

        // Act
        var result = await reports.GetTodaySalesAsync();

        // Assert
        result.Should().Be(new DailySales(0m, 0));
    }

    [Fact]
    public async Task GetTodaySales_DaylightSavingStarts_HandlesSkippedEgyptianMidnight()
    {
        // Arrange: on 24 April 2026 Egypt jumps from 23:59 to 01:00.
        _env.Clock.Now = new DateTimeOffset(2026, 4, 24, 12, 0, 0, TimeSpan.Zero);
        var item = _env.AddMenuItem();
        var dayStart = new DateTime(2026, 4, 23, 22, 0, 0, DateTimeKind.Utc);
        _env.AddOrder(dayStart.AddMinutes(-1), OrderStatus.Paid, (item, 9, 15m));
        _env.AddOrder(dayStart, OrderStatus.Paid, (item, 2, 15m));

        // Act
        var result = await _env.Reports.GetTodaySalesAsync();

        // Assert
        result.Should().Be(new DailySales(30m, 1));
    }

    [Fact]
    public async Task GetTopSellers_NoData_ReturnsEmptyList()
    {
        // Arrange
        var reports = _env.Reports;

        // Act
        var result = await reports.GetTopSellersAsync(ReportPeriod.AllTime);

        // Assert
        result.Should().BeEmpty();
    }

    public void Dispose() => _env.Dispose();
}
