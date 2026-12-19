# Controller and service changes for Ahwa Print

The final source files are the complete implementation. These before/after excerpts record the binding changes relative to the application before the Stitch conversion.

## HomeController

```diff
- Index(ReportPeriod period = ReportPeriod.Today, ...)
+ Index(string range = "today", ...)
+ var period = (range ?? "today").ToLowerInvariant() switch
+ {
+     "week" => ReportPeriod.ThisWeek,
+     "all" => ReportPeriod.AllTime,
+     _ => ReportPeriod.Today
+ };
- .OrderBy(x => x.Id)
+ .OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
- reports.GetTopSellersAsync(period, cancellationToken: cancellationToken)
+ reports.GetTopSellersAsync(period, 3, cancellationToken)
+ StatusCodePage(int code) // renders NotFound/Error with the original HTTP status
```

## CartController

```diff
- CartController(ICartService cart)
+ CartController(ICartService cart, IPartialRenderer renderer)
- Add(int menuItemId, bool fromCart = false, ...)
+ Add(int itemId, string? returnUrl = null, ...)
+ Increase(int itemId, string? returnUrl = null, ...)
- Decrease(int menuItemId)
+ Decrease(int itemId, string? returnUrl = null)
- Remove(int menuItemId)
+ Remove(int itemId, string? returnUrl = null)
- TempData["Success"] / TempData["Error"]
+ TempData["Toast"] = "success|..." / "error|..."
- fromCart ? RedirectToAction("Index") : RedirectToAction("Index", "Home")
+ Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction("Index")
```

`Index` restores checkout input/errors using `CheckoutFormState`. Cart mutation actions share a response method. Native forms use PRG. AJAX responses return the exact `{ ok, count, total, linesHtml, toast }` contract, where Razor renders `_CartLines`. Business failures return `ok: false` with the unchanged authoritative cart. `CartService` and `ICartService` retain the existing server-session cart and availability/quantity checks.

## OrderController and validation

```diff
- OrderController(IOrderService orders, ICartService cart)
+ OrderController(IOrderService orders)
- Create([Bind(Prefix = "Checkout")] CheckoutInput input, ...)
+ Create(CheckoutInput input, ...)
- return View("~/Views/Cart/Index.cshtml", new CartViewModel { ... });
+ CheckoutFormState.Save(TempData, input, ModelState);
+ TempData["Toast"] = "error|معلش، راجع بيانات الطلب وجرب تاني.";
+ return RedirectToAction("Index", "Cart");
```

```diff
- CheckoutInput: StringLength(100)
+ CheckoutInput: StringLength(60), IValidatableObject
+ if (!IsTakeaway && TableNumber is null) yield return table validation error;
- OrderService: CustomerName.Trim().Length > 100
+ OrderService: CustomerName.Length > 60
- EF CustomerName mapping: HasMaxLength(100)
+ EF CustomerName mapping: HasMaxLength(60)
```

Successful checkout still reloads menu prices/availability, copies prices into order lines, clears the cart only after saving, stores the last order ID in Session, and redirects to its private confirmation.

## StaffController

```diff
- StaffController(IOrderService orders, IReportService reports, IConfiguration configuration)
+ StaffController(IOrderService orders, IReportService reports,
+     IConfiguration configuration, IPartialRenderer renderer)
- Login GET => View(new StaffLoginInput())
+ Login GET restores TempData["Login.Error"] into ModelState, then renders a fresh input
- Login POST failure => View(input)
+ Login POST failure => ModelState error + TempData error + RedirectToAction("Login")
+ Advance rejects expectedStatus other than New/Preparing and invalid ModelState
- TempData["Error"] = exception.Message;
+ shared MutationResult(id, ok, message, toBill, cancellationToken)
- CloseBill(int id, ...)
+ CloseBill(int id, string? returnUrl = null, ...)
+ native CloseBill accepts local returnUrl for board redirects
- Today => View(await reports.GetTodaySalesAsync(...))
+ Today => View(new TodayViewModel(
+     await reports.GetTodaySalesAsync(...),
+     await reports.GetTopSellersAsync(ReportPeriod.Today, 5, ...)))
```

`MutationResult` returns native PRG/toasts or JSON containing the current `_OrderCard`, status, and real active-column counts. Served cards post directly to `CloseBill`. Bill closure and the underlying concurrency-safe `OrderService` transition remain intact. The controller-wide PIN filter still protects every staff action except login. A failed login never stores or repopulates the PIN.

## ReportService and view models

```diff
- public record TopSeller(int MenuItemId, string Name, int Quantity);
+ public record TopSeller(int MenuItemId, string Name, int Quantity)
+ {
+     public decimal Revenue { get; init; }
+ }
+ public record TodayViewModel(DailySales Sales, IReadOnlyList<TopSeller> TopSellers)
+ {
+     public decimal AverageBill => Sales.OrderCount == 0 ? 0 : Sales.Revenue / Sales.OrderCount;
+ }
```

After the existing SQL quantity ranking, the report loads only the leading items' matching order lines and sums `UnitPrice × Quantity` in .NET decimal arithmetic. `TopSeller.Revenue` therefore uses saved prices over the same period and all statuses as its quantity. Paid daily revenue/count remains the existing separate report. Cairo time-zone/DST handling and the Saturday week boundary are retained.

## New shared rendering and schema wiring

`IPartialRenderer` / `PartialRenderer` render a named Razor partial with a supplied model and the current controller context. Both enhanced endpoints use these views, so browser HTML and full-page HTML stay consistent. `CartSummaryViewComponent` supplies header/mobile/drawer values through `ICartService`.

`Program.cs` adds DI registrations for `DisplayText` and `IPartialRenderer` plus `UseStatusCodePagesWithReExecute`. The `AhwaPrintBindings` migration adds nullable `MenuItems.Description`, integer `Categories.SortOrder`, and initializes existing category order. The EF snapshot records the customer-name max length of 60. The seeder fills only missing descriptions/photos for original seed names. Other seed values and saved orders remain intact.
