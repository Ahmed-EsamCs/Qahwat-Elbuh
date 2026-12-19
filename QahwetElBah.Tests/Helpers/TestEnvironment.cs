using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using QahwetElBah.Data;
using QahwetElBah.Models;
using QahwetElBah.Services;

namespace QahwetElBah.Tests.Helpers;

public sealed class TestEnvironment : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    public QahwetElBahDbContext Db { get; }
    public FakeSession Session { get; } = new();
    public DefaultHttpContext HttpContext { get; }
    public FixedTimeProvider Clock { get; } = new();
    public CartService Cart { get; }
    public OrderService Orders { get; }
    public ReportService Reports { get; }

    public TestEnvironment()
    {
        _connection.Open();
        var options = new DbContextOptionsBuilder<QahwetElBahDbContext>().UseSqlite(_connection).Options;
        Db = new QahwetElBahDbContext(options);
        Db.Database.EnsureCreated();
        HttpContext = new DefaultHttpContext { Session = Session };
        Cart = new CartService(new HttpContextAccessor { HttpContext = HttpContext }, Db);
        Orders = new OrderService(Db, Cart, Clock);
        Reports = new ReportService(Db, Clock);
    }

    public MenuItem AddMenuItem(string name = "شاي على الفحم", decimal price = 15m, bool available = true)
    {
        var category = Db.Categories.FirstOrDefault() ?? new Category { Name = "مشروبات سخنة" };
        var item = new MenuItem { Name = name, Price = price, IsAvailable = available, Category = category };
        Db.MenuItems.Add(item);
        Db.SaveChanges();
        return item;
    }

    public Order AddOrder(DateTime createdAt, OrderStatus status, params (MenuItem Item, int Quantity, decimal UnitPrice)[] lines)
    {
        var order = new Order
        {
            CustomerName = "أحمد",
            TableNumber = 2,
            CreatedAt = createdAt,
            Status = status,
            Items = lines.Select(x => new OrderItem
            {
                MenuItemId = x.Item.Id,
                Quantity = x.Quantity,
                UnitPrice = x.UnitPrice
            }).ToList()
        };
        Db.Orders.Add(order);
        Db.SaveChanges();
        return order;
    }

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}
