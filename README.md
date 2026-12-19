# Qahwet El Bah / قهوة البح

A small Egyptian street-style coffee shop website built with ASP.NET Core MVC, with an Arabic RTL interface and a local SQLite database.

## Features

- A menu of 20 Egyptian drinks, shisha options, and light bites, grouped into four categories, with EGP prices and availability flags.
- A session cart: add items, increase or decrease quantities, remove a line, and empty the cart.
- Checkout with a customer name and either a table number or takeaway.
- Orders follow **New → Preparing → Served → Paid**, one step at a time.
- A staff order board, itemized bills, cash payment through **Close Bill**, and today's paid sales.
- Three top sellers on the home page, ranked by total quantity, with Today / This Week / All Time filters. The staff daily report shows five; the report service supports up to ten results.
- A shared staff PIN with session protection and antiforgery protection on all POST forms.
- The approved **Ahwa Print** Stitch design: warm paper, Rakkas + Noto Kufi Arabic, flat colors, ink borders, hard shadows, street signs, and receipt tickets. The menu stays in the approved card grid: one column below 900px, two from 900px.
- Accessible cart drawer, mobile navigation, AJAX cart/staff forms, and print-inspired animations with reduced-motion support. Core ordering and staff flows also work without JavaScript.
- Local WebP hero photo and retained menu image assets with source/license credits.
- 65 automated tests covering services, session behavior, reports, staff access, exact form bindings, validation boundaries, local redirects, and AJAX responses. Optional Playwright checks cover all pages at 360/768/1280px.

See [BINDING_NOTES.md](BINDING_NOTES.md) for the export mapping, request contracts, component tree, QA checklist, and design observations. [docs/BACKEND_DIFF.md](docs/BACKEND_DIFF.md) records the controller/service changes.

## Tech stack

| Component | Technology |
| --- | --- |
| Web | ASP.NET Core MVC on .NET 8 |
| Data access | Entity Framework Core 8.0.22 |
| Database | SQLite, a local file with no database server |
| Tests | xUnit, FluentAssertions, SQLite in memory |
| UI | Razor views, Arabic RTL, custom CSS, Google Fonts |

The solution, projects, and application namespaces use `QahwetElBah`.

## Prerequisites

- The **.NET 8 SDK**, version 8.0.400 or a newer 8.0 feature band. `global.json` selects an installed compatible .NET 8 SDK.
- Git if cloning the project.
- Internet access for the initial NuGet restore. Google Fonts are optional at runtime; system font fallbacks work offline.
- Normal operating-system time zone data for `Africa/Cairo`. On minimal Linux systems, install the `tzdata` package.

Node.js, a SQLite command-line tool, and a database server are not required to run the website.

## Run the supplied project

Replace `<repository-url>` with the location where you publish this source. If you already have the source folder, start inside it and skip the first two commands.

```bash
git clone <repository-url> QahwetElBah
cd QahwetElBah
dotnet restore
dotnet tool restore
dotnet ef database update --project QahwetElBah
dotnet run --project QahwetElBah
```

Open **http://localhost:5080**. The launch profile sets this URL.

The initial migration is already included. Do not create another `Init` migration when running this copy. On startup, the application also applies pending migrations and runs the seed method, so an empty installation becomes usable automatically.

The database normally lives at `QahwetElBah/qahwet-el-bah.db`. It is excluded from source control. SQLite database paths are relative to the web application's working directory; the run command above uses the web project directory. The connection string is in `QahwetElBah/appsettings.json`.

Use **Ctrl+C** to stop the server before entering another command in the same terminal, or open a second terminal for tests.

## Run tests

From the solution root:

```bash
dotnet test
```

Every test gets a fresh SQLite database in memory. Session tests use a dictionary-based `FakeSession`. `FixedTimeProvider` makes report dates predictable. Tests do not read or change the shop's database file.

## Staff PIN

Open **http://localhost:5080/Staff/Login**. The default PIN is **`1234`**.

Change it in `QahwetElBah/appsettings.json`, then restart the application:

```json
"StaffPin": "5678"
```

All actions on `StaffController`, including its POST actions, use `StaffPinFilter`; the login actions allow anonymous access. Staff access expires with the session after eight hours of inactivity, or immediately when the staff member logs out. Restarting the app clears in-memory sessions and carts; saved orders stay in SQLite.

Use a four-digit PIN. The login input and keypad accept four Western digits.

This is intentionally a shared PIN with no accounts, individual permissions, login rate limiting, or payment gateway. Use HTTPS when hosting the application outside local development. Payment is recorded only after the staff member receives cash.

## Important behavior

- Checkout reads the current prices from SQLite and copies each price to `OrderItem.UnitPrice`. It also checks that every item is still available. Old bill totals always use the copied prices.
- Table numbers are integers from 1 to 999. Takeaway orders store a null table number.
- Customer names are required and limited to 60 characters in the input model, service, and EF mapping. Optional menu descriptions allow up to 200 characters; `Category.SortOrder` controls category order.
- The bill can close only when the order is Served. Paid is final. The service checks the status shown on the staff form and uses an EF concurrency token to reject stale updates.
- Report dates use **Egyptian local time**, including daylight saving changes. The shop's week starts on **Saturday**.
- Top sellers count quantities from **all order statuses**, grouped by menu item. Equal quantities are ordered by item ID for a stable result.
- Today's revenue and paid-order count include orders **created today that currently have status Paid**. An order created yesterday and paid today is excluded. There is no payment timestamp in the requested minimal model.
- The seed method adds menu data only to a database with no categories or menu items. On later starts it fills missing photo URLs and descriptions for items with the original seeded names, preserving custom content, prices, availability, and orders. It does not create sample orders, so top sellers begin empty.
- Customer confirmation is limited to that session's most recent order. Bills and reports require the staff PIN.

## Pages

| URL | Purpose |
| --- | --- |
| `/` | Menu and top sellers |
| `/?range=today` | Today's top sellers |
| `/?range=week` | This week's top sellers |
| `/?range=all` | All-time top sellers |
| `/Cart` | Cart and checkout |
| `/Order/Confirm/{id}` | Confirmation for the current session's most recent order |
| `/Staff/Login` | Staff PIN entry |
| `/Staff/Orders` | Active orders and the next status button |
| `/Staff/Bill/{id}` | Itemized bill and cash payment |
| `/Staff/Today` | Today's paid revenue and paid-order count |

## Project structure: full source tree

Generated `bin/`, `obj/`, and database files are omitted.

```text
QahwetElBah/
├── .config/
│   └── dotnet-tools.json
├── .gitignore
├── global.json
├── QahwetElBah.sln
├── README.md
├── BINDING_NOTES.md
├── docs/
│   ├── BACKEND_DIFF.md
│   └── EXPLAINED.md
├── qa/
│   ├── package.json
│   ├── package-lock.json
│   └── browser.cjs
├── QahwetElBah/
│   ├── QahwetElBah.csproj
│   ├── Program.cs
│   ├── appsettings.json
│   ├── Properties/
│   │   └── launchSettings.json
│   ├── Controllers/
│   │   ├── HomeController.cs
│   │   ├── CartController.cs
│   │   ├── OrderController.cs
│   │   └── StaffController.cs
│   ├── Data/
│   │   ├── QahwetElBahDbContext.cs
│   │   ├── DbSeeder.cs
│   │   └── Migrations/
│   │       ├── 20261204225612_Init.cs
│   │       ├── 20261204225612_Init.Designer.cs
│   │       ├── 20261205201604_AhwaPrintBindings.cs
│   │       ├── 20261205201604_AhwaPrintBindings.Designer.cs
│   │       └── QahwetElBahDbContextModelSnapshot.cs
│   ├── Filters/
│   │   └── StaffPinFilter.cs
│   ├── Helpers/
│   │   ├── CheckoutFormState.cs
│   │   └── DisplayText.cs
│   ├── Models/
│   │   ├── Category.cs
│   │   ├── MenuItem.cs
│   │   ├── Order.cs
│   │   ├── OrderItem.cs
│   │   └── OrderStatus.cs
│   ├── Services/
│   │   ├── ICartService.cs
│   │   ├── CartService.cs
│   │   ├── IOrderService.cs
│   │   ├── OrderService.cs
│   │   ├── IReportService.cs
│   │   ├── ReportService.cs
│   │   ├── IPartialRenderer.cs
│   │   └── PartialRenderer.cs
│   ├── ViewComponents/
│   │   └── CartSummaryViewComponent.cs
│   ├── ViewModels/
│   │   ├── CartLine.cs
│   │   ├── CartViewModel.cs
│   │   ├── CheckoutInput.cs
│   │   ├── ComponentModels.cs
│   │   ├── HomeViewModel.cs
│   │   ├── ReportModels.cs
│   │   └── StaffLoginInput.cs
│   ├── Views/
│   │   ├── _ViewImports.cshtml
│   │   ├── _ViewStart.cshtml
│   │   ├── Shared/
│   │   │   ├── _Layout.cshtml
│   │   │   ├── _StaffLayout.cshtml
│   │   │   ├── _DocumentHead.cshtml
│   │   │   ├── _Header.cshtml
│   │   │   ├── _NavigationLinks.cshtml
│   │   │   ├── _Footer.cshtml
│   │   │   ├── _Toasts.cshtml
│   │   │   ├── _Sign.cshtml
│   │   │   ├── _MenuRow.cshtml
│   │   │   ├── _TopSellerCard.cshtml
│   │   │   ├── _CartLines.cshtml
│   │   │   ├── _CheckoutForm.cshtml
│   │   │   ├── _OrderCard.cshtml
│   │   │   ├── _StatCard.cshtml
│   │   │   ├── _TopFiveRow.cshtml
│   │   │   ├── _StatusStamp.cshtml
│   │   │   └── Components/CartSummary/Default.cshtml
│   │   ├── Home/
│   │   │   ├── Index.cshtml
│   │   │   ├── NotFound.cshtml
│   │   │   └── Error.cshtml
│   │   ├── Cart/
│   │   │   └── Index.cshtml
│   │   ├── Order/
│   │   │   └── Confirm.cshtml
│   │   └── Staff/
│   │       ├── Login.cshtml
│   │       ├── _ViewStart.cshtml
│   │       ├── Orders.cshtml
│   │       ├── Bill.cshtml
│   │       └── Today.cshtml
│   └── wwwroot/
│       ├── css/
│       │   ├── site.css
│       │   └── animations.css
│       ├── js/
│       │   └── site.js
│       └── images/
│           ├── README.md
│           ├── credits.html
│           ├── hero-tea.webp
│           ├── egyptian-tea.webp
│           ├── mint-tea.webp
│           ├── milk-tea.webp
│           ├── turkish-coffee.webp
│           ├── anise.webp
│           ├── sahlab.webp
│           ├── lemonade.webp
│           ├── mint-lemonade.webp
│           ├── sugarcane.webp
│           ├── hibiscus.webp
│           ├── shisha.webp
│           ├── feteer.webp
│           ├── feteer-cheese.webp
│           ├── falafel.webp
│           └── foul.webp
└── QahwetElBah.Tests/
    ├── QahwetElBah.Tests.csproj
    ├── CartServiceTests.cs
    ├── OrderServiceTests.cs
    ├── ReportServiceTests.cs
    ├── StaffControllerTests.cs
    ├── BindingTests.cs
    └── Helpers/
        ├── FakeSession.cs
        ├── FixedTimeProvider.cs
        ├── MvcTestSetup.cs
        └── TestEnvironment.cs
```

## Order status flow

```mermaid
stateDiagram-v2
    [*] --> New
    New --> Preparing: Start preparation
    Preparing --> Served: Deliver the order
    Served --> Paid: Receive cash / Close Bill
    Paid --> [*]
```

The UI labels are **جديد / بيتحضّر / اتسلّم / اتدفع**. `OrderService` enforces every transition; submitting a different status or closing a bill early cannot skip steps.

## Seed menu and prices

`QahwetElBah/Data/DbSeeder.cs` contains all seed values. Every initial item is available and has a local photo URL and description. Variations of the same drink or dish can share a photo. The approved Ahwa Print stylesheet hides menu media boxes; the hero photo remains visible.

| Category | Item | EGP |
| --- | --- | ---: |
| Hot Drinks / مشروبات سخنة | شاي على الفحم | 15 |
| Hot Drinks / مشروبات سخنة | شاي بالنعناع | 18 |
| Hot Drinks / مشروبات سخنة | شاي بلبن | 25 |
| Hot Drinks / مشروبات سخنة | قهوة تركي سادة | 25 |
| Hot Drinks / مشروبات سخنة | قهوة تركي مظبوط | 25 |
| Hot Drinks / مشروبات سخنة | قهوة تركي زيادة | 25 |
| Hot Drinks / مشروبات سخنة | ينسون | 18 |
| Hot Drinks / مشروبات سخنة | سحلب بالمكسرات | 40 |
| Cold Drinks / مشروبات ساقعة | عصير ليمون | 30 |
| Cold Drinks / مشروبات ساقعة | ليمون بالنعناع | 35 |
| Cold Drinks / مشروبات ساقعة | قصب ساقع | 20 |
| Cold Drinks / مشروبات ساقعة | كركديه ساقع | 25 |
| Shisha / شيشة | شيشة تفاح | 65 |
| Shisha / شيشة | شيشة نعناع | 65 |
| Shisha / شيشة | شيشة مخلوطة | 75 |
| Light Bites / حاجة تتاكل | فطير مشلتت بالعسل | 55 |
| Light Bites / حاجة تتاكل | فطير بالجبنة | 50 |
| Light Bites / حاجة تتاكل | ساندوتش طعمية | 12 |
| Light Bites / حاجة تتاكل | ساندوتش فول | 15 |
| Light Bites / حاجة تتاكل | طبق فول بالزيت الحار | 30 |

## Photos

The hero uses a real photograph stored in `QahwetElBah/wwwroot/images/`. The prior menu image assets and database image URLs remain available; the approved Ahwa Print CSS hides menu media boxes and the top-seller cards use text and prices. WebP files load locally with no external image service.

Photographer credits, original source links, and licenses are in [the image credits](QahwetElBah/wwwroot/images/README.md) and the retained `/images/credits.html` page. These are representative photographs of the food and atmosphere. The anise image shows anise seeds, and the foul photo illustrates both the plate and sandwich filling.

The Ahwa Print conversion adds its own migration for descriptions and category ordering. Restarting applies pending migrations and fills missing image URLs/descriptions for original menu names without a database reset.

## Requested scaffold commands, in the original order

These are the requested commands verbatim, for reference when creating an empty solution. The supplied source already contains the projects, references, and initial migration. Replace generated template code with this source before migrating or running.

The bare package commands below can now select an EF Core major version newer than .NET 8 supports. For a new scaffold, use the version-pinned package equivalents immediately after this block. Run the scaffold with a .NET 8 SDK. Stop `dotnet run` with Ctrl+C before the last command.

```bash
dotnet new sln -n QahwetElBah
dotnet new mvc -n QahwetElBah
dotnet new xunit -n QahwetElBah.Tests
dotnet sln add QahwetElBah QahwetElBah.Tests
dotnet add QahwetElBah package Microsoft.EntityFrameworkCore.Sqlite
dotnet add QahwetElBah package Microsoft.EntityFrameworkCore.Design
dotnet add QahwetElBah.Tests package FluentAssertions
dotnet add QahwetElBah.Tests package Microsoft.EntityFrameworkCore.InMemory
dotnet add QahwetElBah.Tests reference QahwetElBah
dotnet ef migrations add Init --project QahwetElBah
dotnet ef database update --project QahwetElBah
dotnet run --project QahwetElBah
dotnet test
```

Version-pinned package equivalents for .NET 8:

```bash
dotnet add QahwetElBah package Microsoft.EntityFrameworkCore.Sqlite --version 8.0.22
dotnet add QahwetElBah package Microsoft.EntityFrameworkCore.Design --version 8.0.22
dotnet add QahwetElBah.Tests package FluentAssertions --version 6.12.2
dotnet add QahwetElBah.Tests package Microsoft.EntityFrameworkCore.InMemory --version 8.0.22
```

For this source, `dotnet tool restore` installs the local EF Core 8.0.22 tool from `.config/dotnet-tools.json`, even if a different global EF tool is installed. For an empty scaffold without that manifest, run `dotnet new tool-manifest` followed by `dotnet tool install dotnet-ef --version 8.0.22` before creating the initial migration.

When adding a later schema change to this repository, give it a new name:

```bash
dotnet ef migrations add DescribeYourChange --project QahwetElBah --output-dir Data/Migrations
dotnet ef database update --project QahwetElBah
```

## Roadmap

Possible future additions include a menu editing screen, individual staff accounts, and a payment timestamp for reports based on when cash was received. Printable itemized bills are included.

For a beginner-friendly explanation of the source, read [docs/EXPLAINED.md](docs/EXPLAINED.md).
