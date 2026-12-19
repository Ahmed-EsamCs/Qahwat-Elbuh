# Qahwet El Bah / قهوة البح — Explained

## 1. What the project does

Qahwet El Bah is a small website for قهوة البح, a traditional Egyptian coffee shop. Customers browse the menu, put items in a cart, enter their name and table number, and send an order. They can choose takeaway instead of a table.

Staff enter a shared PIN to see active orders. They prepare an order, mark it served, and close its bill after receiving cash. A report shows today's paid sales. The home page shows the items customers order most often.

Everything runs in one ASP.NET Core application. SQLite keeps the permanent data in a file, so there is no separate database server to install.

## 2. How the parts work together

The application uses MVC. A **controller** receives a browser request. A **service** does the work and applies the shop's rules. A **view** turns the result into HTML for the customer or staff member.

The database context, `QahwetElBahDbContext`, is the application's connection to the database. Services use it to read menu prices, save orders, and build reports. The cart uses Session because it belongs to one visitor and has not become a saved order yet.

For example, adding tea follows this path:

```text
Customer taps Add
    → CartController.Add
    → CartService.AddItemAsync
    → Check the item in SQLite
    → Save the cart as JSON in Session
    → Redirect back to the menu
```

Checkout follows a slightly different path:

```text
Customer taps Send Order
    → OrderController.Create
    → OrderService.CreateOrderAsync
    → Read the cart and current menu prices
    → Save Order + OrderItems to SQLite
    → Empty the cart
    → Show Order/Confirm
```

Controllers handle web details such as form validation, redirects, and choosing a view. The service decides whether an item is available, whether a table number is needed, and whether an order can move forward. Keeping these rules in services makes them easier to test.

`HomeController` performs a simple read of categories and menu items. It asks `IReportService` for top sellers. There is no separate menu service because the menu only needs a basic read in this version.

`Program.cs` connects these pieces through dependency injection. For example, asking for `ICartService` gives a controller a `CartService` instance for that request.

## 3. What each table stores

### Category

`Category` has `Id`, `Name`, and `SortOrder`. A row represents a menu section, such as مشروبات سخنة. `SortOrder` controls its position, with ID breaking ties. Its `MenuItems` navigation property lets EF Core load the section's items; it is not another database column.

### MenuItem

`MenuItem` has `Id`, `Name`, optional `Description` (up to 200 characters), `Price`, optional `ImageUrl`, `CategoryId`, and `IsAvailable`. `CategoryId` connects it to a category. Setting `IsAvailable` to false keeps the item visible, adds the approved طنش sign, strikes through its name, and disables its Add button.

Prices are C# `decimal` values, which are suitable for money. `DisplayText.Money` labels them in Egyptian pounds, ج.م, using Western digits and thousands separators.

Local optimized WebP photos remain in `wwwroot/images/` with photographer credits and licenses in `credits.html` and `README.md`. The Ahwa Print hero uses its local photo; the approved exported CSS hides the menu media boxes and top-seller cards use text and prices.

### Order

`Order` has `Id`, `CustomerName`, nullable `TableNumber`, `IsTakeaway`, `Status`, and `CreatedAt`. Its `Items` property connects it to its order lines.

The creation time is saved in UTC. Reports convert Egyptian date boundaries to UTC when filtering records. Keeping the saved timestamp in UTC avoids depending on the server's own time zone.

### OrderItem

`OrderItem` has `Id`, `OrderId`, `MenuItemId`, `Quantity`, and `UnitPrice`. One row means, for example, two cups of tea in order 12.

`OrderId` points to the order. `MenuItemId` points to the menu item. The navigation properties let code read the connected order and item. EF Core creates foreign keys to keep these connections valid.

### Why copy UnitPrice?

Suppose tea costs 15 EGP when a customer orders two cups. The order line saves `Quantity = 2` and `UnitPrice = 15`. Its total is 30 EGP.

Tomorrow, the menu price might become 20 EGP. The old order must still total 30 EGP. Bills therefore use `OrderItem.UnitPrice`, which was copied at checkout, rather than the current `MenuItem.Price`.

The cart's displayed price is only a preview. Checkout reads the database price again and uses that current value. It never trusts a price submitted by the browser or saved earlier in Session.

## 4. How the features work

### Menu

1. `HomeController.Index` loads categories and their items from SQLite.
2. `Home/Index.cshtml` groups the cards under each category heading.
3. Each card shows the Arabic name, optional description, price, and availability using the approved markup.
4. The Add form sends `itemId` to `CartController.Add` using POST.

Only the item ID is needed from the browser. `CartService` checks the database for its name, price, and availability. Editing a disabled button in the browser cannot make an unavailable item orderable.

### Cart

1. The browser keeps a session cookie. The server keeps that session's cart data in memory.
2. `CartService` reads JSON from the `QahwetElBah.Cart` session key into `CartLine` objects.
3. Adding a new item creates a line with quantity one. Adding it again increases the quantity.
4. Decrease subtracts one. Reaching zero removes the line.
5. Remove deletes one complete line. Clear removes the whole cart.
6. The total is the sum of `UnitPrice × Quantity` for every cart line.

An item can have at most 99 units per cart. Every update saves the JSON back to Session. A fresh `CartService` on the next request reads the same data through the visitor's cookie.

Sessions expire after eight hours of inactivity. Restarting the app also clears them because this project uses an in-memory session store. Customers should submit their cart to save a permanent order.

All cart changes use ordinary HTML forms. With JavaScript enabled, `data-ajax="cart"` forms fetch a server response with count, total, and rendered `_CartLines` HTML. The header badge, mobile bar, drawer, and checkout total update together. If fetching fails, the same form submits normally. The website does not require JavaScript for ordering.

### Orders and checkout

1. The customer enters their name and either a table number or selects takeaway.
2. MVC validates the input types, required name (maximum 60 characters), and table number range. The exact field names are `CustomerName`, `TableNumber`, and `IsTakeaway`, without a prefix.
3. `OrderService` rejects an empty cart. It also validates the name and requires a table from 1 to 999 for a dine-in order.
4. It loads every selected menu item again. A missing or unavailable item stops checkout and leaves the cart intact.
5. It creates an order with status `New`, a UTC creation time, and one `OrderItem` for each cart line. Takeaway orders store a null table number.
6. EF Core saves the order and its lines together. After a successful save, the service clears the cart.
7. The controller remembers the order ID in Session and redirects to the confirmation page.

The session check means a customer cannot open another visitor's confirmation just by guessing an order ID. It permits the current session's most recent confirmation. Staff can open any bill after entering the PIN.

Invalid checkout also redirects to `/Cart`. `CheckoutFormState` saves the input and validation messages in TempData so the next GET can restore them. Refreshing that page repeats a GET instead of resubmitting an order.

### Billing

1. A staff member opens **الحساب** from an order card.
2. `OrderService.GetOrderAsync` loads the order, its lines, and the connected menu items.
3. The bill shows the item name, quantity, saved unit price, and line total.
4. `OrderService.CalculateTotal` adds the line totals. There are no extra fees or payment integrations.
5. The bill's **اقفل الحساب** button is enabled only when the order is Served. A Paid bill retains the disabled button and an اتدفع stamp.
6. After receiving cash, staff press that button. `CloseBillAsync` checks the order is Served and advances it to Paid.

Orders disappear from the active board after payment. Their records and bills remain in SQLite. The board also uses `CloseBill` for payment; `Advance` accepts only New → Preparing and Preparing → Served. AJAX responses return the updated order card and real column counts.

### Today's sales

`ReportService` finds the beginning and end of today in Egypt. It includes only orders inside that interval with status Paid. It returns both their combined bill value and their count.

The requested model has `CreatedAt` but no `PaidAt`. Therefore, this report means “orders created today that are now Paid.” A bill created yesterday and paid today does not appear in today's total. Both the revenue and the displayed order count refer to paid orders.

SQLite stores these decimal prices as text and does not directly support the EF Core decimal `SUM` needed here. The service loads the qualifying orders and adds their saved decimal values in C#. This keeps money calculations exact for this small application.

### Top sellers

Top sellers measure units ordered. An order for three teas contributes three to tea's count, even though it is one order. All statuses count because this list measures ordering activity.

The report works in this order:

1. Select the orders in Today, This Week, or All Time.
2. Select their `OrderItems`.
3. Group the lines by menu item ID and name.
4. Sum each group's `Quantity`.
5. Sort by that sum, largest first. Break ties by item ID.
6. Take the requested number of results, up to ten. The home page asks for three to match the supplied export; the staff daily report asks for five.

For example:

| Order | Item | Quantity |
| --- | --- | ---: |
| 1 | Tea | 2 |
| 1 | Coffee | 1 |
| 2 | Tea | 3 |

The groups become **Tea: 5** and **Coffee: 1**. Tea gets rank badge 1. This counts units, rather than the number of order-line rows.

The main LINQ expression is:

```csharp
.GroupBy(x => new { x.MenuItemId, x.MenuItem.Name })
.Select(g => new
{
    g.Key.MenuItemId,
    g.Key.Name,
    Quantity = g.Sum(x => x.Quantity)
})
.OrderByDescending(x => x.Quantity)
.ThenBy(x => x.MenuItemId)
.Take(Math.Min(limit, 10))
```

EF Core translates this grouping, integer sum, sorting, and limit into SQL. The service then turns the result into `TopSeller` records for the view.

The daily top-five rows also show each item's value, calculated from saved `OrderItem.UnitPrice × Quantity` inside the same date filter. This item activity includes all statuses; the two headline sales cards count only Paid orders.

Today uses Egyptian midnight to the next Egyptian midnight. This Week uses Saturday to the next Saturday. All Time has no date filter. The code accounts for Egypt's spring daylight saving change, when the day begins at 01:00 because midnight is skipped.

A new database has no orders, so the page starts with a friendly empty message. It does not invent rankings from the seed menu.

## 5. The order status flow

```mermaid
flowchart LR
    New["New / جديد"] --> Preparing["Preparing / بيتحضّر"]
    Preparing --> Served["Served / اتسلّم"]
    Served --> Paid["Paid / اتدفع"]
```

`OrderStatus` is an enum: a small named set of allowed values. `OrderService` uses a switch to choose the next value. A caller supplies the status shown on the form, rather than choosing an arbitrary destination.

For example, a New order can only become Preparing. Asking to close its bill fails because `CloseBillAsync` expects Served. Trying to advance a Paid order also fails. There is no backward transition.

Checking the expected status also handles an old browser tab. If another staff member already advanced the order, submitting the old form shows a message asking the user to refresh. The status is an EF Core concurrency token, so a conflicting save is rejected too.

These checks live in the service, so hiding buttons is not the only protection.

## 6. How staff PIN protection works

`appsettings.json` contains `"StaffPin": "1234"`. There is no users table. The login form sends the entered PIN to `StaffController.Login`.

When it matches the configured PIN, the controller writes `"true"` to the session key `QahwetElBah.StaffAuthenticated`. A wrong PIN returns the form with an Arabic error message.

`StaffController` has a controller-wide `StaffPinFilter`. Before a protected action runs, the filter checks that session value. If it is absent, it redirects to `/Staff/Login`. The login actions have `AllowAnonymous`, so people can reach the PIN form before signing in.

Logout removes the staff flag. It leaves that browser's cart alone. Staff pages send no-cache headers to avoid showing an old authenticated page from a browser cache.

All POST actions also pass the global antiforgery check. Razor form tag helpers add a hidden token, and ASP.NET Core checks it against the visitor's antiforgery cookie. A request without a valid token is rejected before it changes data.

The PIN is intentionally simple. Everyone shares it, it is stored as plain configuration, and there is no login rate limiting, user identity, or audit trail. Use it for the requested small shop setup and serve the site over HTTPS when hosting it. Stronger authentication belongs in a future version if the shop needs it.

## 7. How the tests work

The separate `QahwetElBah.Tests` project contains xUnit tests. FluentAssertions makes their checks read clearly, such as `quantity.Should().Be(2)`.

Each test follows **AAA**:

- **Arrange:** create the data and service needed for the example.
- **Act:** run the operation being tested.
- **Assert:** check the result.

For example, the repeated-item test first creates tea and adds it once. It then adds tea again. Finally, it checks that the cart has one line with quantity two.

`TestEnvironment` opens a new SQLite `:memory:` connection for each test. It creates the schema and closes the connection at the end. SQLite then discards that entire database. An order or price change from one test cannot affect another test.

Using SQLite in memory also checks real SQLite query translation and foreign keys. This matters for grouped top-seller queries, which can behave differently in a fake database provider. `EnsureCreated` is used only for the temporary test database; the real application uses migrations.

`FakeSession` implements `ISession` with a `Dictionary<string, byte[]>`. This gives the cart and staff login a session without starting a web server or requiring browser cookies.

`FixedTimeProvider` supplies a known current time. Tests can create records for today, yesterday, earlier this week, and the daylight saving boundary without depending on the day the test suite runs.

The services have interfaces so controllers depend on the operations they need, rather than a particular implementation. Tests or future callers can supply a fake implementation. The service tests here use the real services with a disposable database and fake session.

The tests cover:

| Area | What is checked |
| --- | --- |
| Cart | New lines, repeated items, decrease, zero removal, remove, clear, totals, session persistence, unavailable items |
| Orders | Saved New orders, current price copying, empty carts, table rules, takeaway, availability changes, exact status sequence, Paid rejection, stale forms, early-payment rejection, bill totals, historical prices |
| Reports | Quantity ranking, date filters, Saturday week boundary, result limits, paid-only totals, yesterday/tomorrow exclusion, Egyptian midnight, daylight saving, empty data |
| Staff controller/filter | Every protected staff action redirects without authentication, correct PIN, wrong PIN, anonymous login, logout |

MVC normally runs authorization filters before controller actions. The light staff tests construct the filter context explicitly, check that the controller registers the filter, and verify its redirects. Calling an action directly in a unit test would otherwise bypass MVC's filter pipeline.

Run the full suite from the solution root:

```bash
dotnet test
```

## 8. Add a menu item or change a price

There is no menu editing screen in this core version. For a brand-new database, add an item to `DbSeeder.cs`, using an unused ID and an existing category ID:

```csharp
Item(21, "نعناع سخن", 18m, 1, "mint-tea")
```

Add it to the `menuItems` array in `DbSeeder.cs`. The final argument is the photo's filename without `.webp`; the helper turns it into `/images/mint-tea.webp`. You can also change a seed price there before creating a new database. Ordinary seed data changes do not change the table structure, so they do not need a schema migration.

The seed method adds the full menu only when the database has no categories or menu items. On later starts, it fills missing image URLs and descriptions for items with the original seeded names. It preserves existing custom content, prices, availability, and orders. Editing a seed price therefore does not update an existing shop database.

For an existing database, stop the app and use a SQLite editor to add the row or change its price. For example, the optional SQLite command-line tool can run these commands from the solution root:

```bash
sqlite3 QahwetElBah/qahwet-el-bah.db
```

Inside its prompt:

```sql
INSERT INTO MenuItems (Name, Price, ImageUrl, CategoryId, IsAvailable)
VALUES ('نعناع سخن', '18.00', NULL, 1, 1);

UPDATE MenuItems SET Price = '20.00' WHERE Id = 1;

UPDATE MenuItems SET IsAvailable = 0 WHERE Id = 8;
```

Type `.quit` to leave the SQLite prompt, then restart the app. You can use a visual SQLite editor instead; this tool is not an application prerequisite.

To add a picture, place the file under `wwwroot/images/` and set that item's `ImageUrl` to `/images/your-file.webp` or the actual image filename. The original menu items already have photos; restarting the application fills their missing image URLs automatically. The approved stylesheet hides these menu media boxes. Record the photographer and license when adding a third-party image.

Avoid deleting menu items that have been ordered. A foreign key protects those order lines. Mark an item unavailable when the shop stops selling it.

For a disposable development database, another option is to stop the app, remove its database file, and run it again to rebuild and reseed. This erases all saved orders, so use it only when you want a fresh development database.

## 9. Glossary

| Term | Plain meaning |
| --- | --- |
| MVC | Model–View–Controller: a way to organize data, HTML pages, and web request handlers. |
| Controller | A class whose actions receive browser requests and return views or redirects. |
| Service | A class that performs application work and enforces business rules. |
| Razor | The `.cshtml` view format, which mixes HTML with small C# expressions. |
| EF Core | Entity Framework Core: a library that connects C# objects and LINQ queries to database tables. |
| SQLite | A database stored in a file, or temporarily in memory, with no separate server process. |
| Session | Temporary server-side data associated with one browser through a cookie. |
| Migration | A versioned description of how the database schema should change. |
| Seed | Starter data inserted into a fresh database, such as the first menu. |
| Enum | A named set of values, such as New, Preparing, Served, and Paid. |
| LINQ | C# syntax and methods for filtering, grouping, and selecting data. |
| UTC | A shared reference time used to store timestamps consistently. |
| xUnit | The test framework that discovers and runs methods marked `[Fact]` or `[Theory]`. |
| Mock / Fake | A test replacement for a real dependency. This project uses a dictionary-based fake session. |
| Dependency injection | Providing a class with the services it needs instead of making it create them itself. |
| Antiforgery token | A form value checked by the server to help reject unwanted cross-site form submissions. |

## 10. Common problems and fixes

### The .NET SDK cannot be found or is incompatible

Run `dotnet --list-sdks`. Install the .NET 8 SDK, version 8.0.400 or later in the 8.0 line. The application targets `net8.0`, and `global.json` keeps the selected SDK in that major version. Having only .NET 10 installed does not satisfy this project's SDK selection.

### `dotnet ef` is missing, or reports a different major version

From the solution root, run:

```bash
dotnet tool restore
dotnet ef --version
```

The local manifest pins the EF tool to 8.0.22. It takes precedence over a different global tool when you are inside this repository. Run `dotnet restore` too if package restore has not completed.

### Migration errors or “no such table”

Confirm that you are inside the solution root and run:

```bash
dotnet restore
dotnet ef database update --project QahwetElBah
```

The initial migration already exists. Creating another migration called `Init` produces a duplicate-name error. Use a new descriptive migration name only when you actually change the schema.

Do not use `EnsureCreated` on the real database. It bypasses migration history. If an earlier experiment created an incompatible disposable database, stop the app and recreate that development database. Preserve or back up any real order data first.

Check `ConnectionStrings:DefaultConnection` if the app and the EF tool appear to use different files. An absolute SQLite file path can remove uncertainty when running from a custom working directory.

### The port is already in use

Stop the other application or start this one on another port:

```bash
dotnet run --project QahwetElBah --no-launch-profile --urls http://localhost:5081
```

Then open `http://localhost:5081`.

### The menu is empty

Run the web app, not just `dotnet ef database update`. The migration creates the tables; the seed method runs when the app starts.

Check that the app is opening the database you expect. Also check `DbSeeder.SeedAsync`: it deliberately skips a database with existing categories or menu items. A manually edited database with categories but no menu items will need its missing menu inserted, or a fresh development database.

### Top sellers are empty

The seed creates menu items, not orders. Send an order, then check Today or All Time. Today's and this week's filters use Egyptian local dates, and the week begins Saturday.

### Today's revenue is zero

New, Preparing, and Served orders do not count as paid revenue. Move a test order through the full sequence and close its bill. The order must also have been created today in Egypt.

### The cart disappeared or staff were logged out

The session may have expired, the app may have restarted, or the browser may have blocked cookies. Saved orders remain in SQLite. Use the same hostname consistently: `localhost` and `127.0.0.1` have separate browser cookies.

### A form returns HTTP 400

Open the page again and submit its normal form. The antiforgery check requires the token and cookie generated by the site. A hand-written POST without that token is rejected intentionally.

### Time zone data is missing

On a minimal Linux installation, install the operating system's `tzdata` package. The report service needs `Africa/Cairo` to determine the shop's local dates and daylight saving rules.

### Fonts do not load

Google Fonts needs internet access. The site falls back to installed sans-serif fonts, and all ordering functions still work.

The complete source tree, menu seed table, startup commands, original scaffold command sequence, and roadmap are in [README.md](../README.md).
