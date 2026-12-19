# Ahwa Print binding notes

The approved Stitch HTML is now bound to the existing QahwetElBah MVC application. Shop names remain **Qahwet El Bah / قهوة البح**, and application namespaces remain `QahwetElBah`.

## Approved source and fidelity

Source archive: `stitch_you_are_a_senior_product_designer_and.zip`, supplied from `/home/dev-ahmed-essam/Desktop/Qahwat-Elbouh/`. The ten supplied pages/states and `ahwa_print_design_system.md` were inspected. The rendered HTML exports take precedence when the design-system prose conflicts with them.

Preserved: RTL Arabic copy, page/component class names, square paper/ticket surfaces, exact palette, Rakkas + Noto Kufi Arabic, 2px ink frames, hard offset shadows, street signs, hero side panel, menu card grid, and exported emoji decorations. The menu is one column below 900px and two columns from 900px. The home page renders three real top sellers, matching its three-card export.

Permitted corrections: a single font import; light-only metadata; no theme toggle/state; no mock cart or sample orders; undefined-token replacement; external CSS/JS; backend values; mobile navigation; accessible drawer; responsive overflow fixes; requested animations. All `data-*` binding hooks are retained and populated. The unused `data-menu-skeleton` stays hidden because menu data arrives in the first server response.

Token cleanup: `--coral` → `--sign-red`, `--saffron` → `--mustard`, `--sea-foam` → `--tile-cobalt`, `--border-strong` → `--ink`. The final stylesheets have 42 declared custom properties, 32 referenced properties, and zero undefined references. `.mashrabiya-divider` became `.tile-strip`. The source audit found no theme/storage/mock code, duplicate font imports, old fonts, or inline page styles/handlers.

## Export-to-view mapping

| Export folder | Implementation |
| --- | --- |
| `home_desktop` | `Views/Home/Index.cshtml`, `_MenuRow`, `_TopSellerCard`, `_Sign` |
| `cart_cart_desktop` | `Views/Cart/Index.cshtml`, `_CartLines`, `_CheckoutForm` |
| `order_confirm_order_confirm_id_desktop` | `Views/Order/Confirm.cshtml` |
| `staff_login_staff_login_desktop` | `Views/Staff/Login.cshtml` |
| `staff_orders_staff_orders_desktop` | `Views/Staff/Orders.cshtml`, `_OrderCard` |
| `staff_bill_staff_bill_id_desktop` | `Views/Staff/Bill.cshtml`, `_StatusStamp` |
| `staff_today_staff_today_desktop` | `Views/Staff/Today.cshtml`, `_StatCard`, `_TopFiveRow` |
| `404_page_desktop` | `Views/Home/NotFound.cshtml`, status-code re-execution preserves HTTP 404 |
| `empty_cart_state` | `_CartLines` when no lines remain |
| `out_of_stock_menu_row` | `_MenuRow` when `IsAvailable == false` |

Shared page shell: customer `_Layout`, staff `_StaffLayout`, `_DocumentHead`, `_Header`, `_NavigationLinks`, `_Footer`, `_Toasts`. Both layouts load `wwwroot/css/site.css`, `wwwroot/css/animations.css`, and `wwwroot/js/site.js`. There are no inline page styles or event handlers; the requested head script only adds `html.js`.

## Request contract

Every POST uses MVC form tag helpers and the existing global antiforgery filter. Token placeholders from the exports were removed. Non-AJAX mutations use POST → redirect → GET. Return URLs are accepted only through `Url.IsLocalUrl`.

| Method and route | Fields / behavior |
| --- | --- |
| `GET /?range=today\|week\|all` | Unknown/empty range uses today; Saturday starts the Egyptian week |
| `GET /Cart` | Session cart and checkout; restores input/errors after failed checkout |
| `POST /Cart/Add` | `itemId`, optional local `returnUrl` |
| `POST /Cart/Increase` | `itemId`, optional local `returnUrl` |
| `POST /Cart/Decrease` | `itemId`, optional local `returnUrl`; zero removes the line |
| `POST /Cart/Remove` | `itemId`, optional local `returnUrl` |
| `POST /Cart/Clear` | Optional local `returnUrl`; retained service action |
| `POST /Order/Create` | `CustomerName`, `TableNumber`, `IsTakeaway`, all unprefixed |
| `GET /Order/Confirm/{id}` | Current session's most recent order only |
| `GET/POST /Staff/Login` | `Pin`, four digits; wrong PIN redirects with a ModelState error and red sign |
| `GET /Staff/Orders` | Active orders in New, Preparing, Served columns with real counts |
| `POST /Staff/Advance/{id}` | `expectedStatus`; accepts New/Preparing only |
| `GET /Staff/Bill/{id}` | Saved order prices and status |
| `POST /Staff/CloseBill/{id}` | Served → Paid; optional local `returnUrl` |
| `GET /Staff/Today` | Paid sales summary and real daily top-five item activity |
| `POST /Staff/Logout` | Clears the staff session |

`TempData["Toast"]` uses `success|message` or `error|message`. Messages render in a polite live region, can be dismissed, and expire after five seconds with JS; hovering or focusing a toast pauses its timer.

### Progressive cart and staff updates

Cart forms have `data-ajax="cart"`. Fetch submits the original form, including antiforgery token, with `X-Requested-With: XMLHttpRequest`. The server returns:

```json
{ "ok": true, "count": 3, "total": 105, "linesHtml": "<article ...>...</article>", "toast": "success|اتضاف لطلباتك يا ريّس" }
```

`count` is total units, `total` is a decimal JSON number, and `linesHtml` is rendered by Razor from `_CartLines`. The same response updates header count, mobile count/total, drawer lines/total, cart-page lines, and checkout totals. The browser formats EGP with Western digits. There is no browser-owned cart. Same-page mutations are queued to prevent fast requests overwriting one session cart. A failed fetch falls back to native form submission.

Staff board forms use `data-ajax="staff"`. Their JSON includes `ok`, `id`, `status`, `cardHtml`, `counts` (`New`, `Preparing`, `Served`), and `toast`. An empty `cardHtml` removes a Paid/missing order. The replacement card comes from `_OrderCard`, and the browser moves cards with FLIP, updates real counts/empty signs, and restores keyboard focus. Stale state errors return the current server card. Optional background polling was omitted.

## Models, helpers, configuration, and data

- `MenuItem.Description`: nullable, max 200 in EF. Empty descriptions render no paragraph.
- `Category.SortOrder`: persisted integer; ordering falls back to ID. The migration initializes existing categories to ID order.
- `CustomerName`: required, max 60 in `CheckoutInput`, `OrderService`, and EF mapping. SQLite does not enforce declared text lengths; the MVC/service checks enforce new input. Existing historical names are preserved.
- `TableNumber`: nullable integer, 1–999; required server-side for dine-in. No-JS takeaway works without a table. JS disables the table field for takeaway and requires it for dine-in.
- `CartSummaryViewComponent`: reads count/total/lines through `ICartService`; placements are `header`, `mobile`, `drawer`.
- `DisplayText.Money(decimal)`: invariant `#,0.##` plus ` ج.م`, e.g. `1,234.5 ج.م`. `Number` handles counters; `TimeAgoArabic(DateTime)` uses the injected clock. `OrderStatus.ToArabic()` returns جديد / بيتحضّر / اتسلّم / اتدفع.
- `Shop:OpeningText` and `Shop:BrandSubtitle` in `appsettings.json`: edit the customer opening line and subtitle; null/empty values suppress their elements. Staff subtitles retain each exported page's label.
- `AhwaPrintBindings` is an additional migration; the original `Init` is retained. Startup applies pending migrations as before. Existing names, prices, availability, photo URLs, and orders are preserved. Missing descriptions/photos are filled only for matching original seed names.
- Checkout still reloads database prices and copies them to `OrderItem.UnitPrice`. Status concurrency protection and strict sequence remain in the service.
- All reports use `Africa/Cairo` boundaries and handle daylight saving. Daily sales count orders created today that currently are Paid, because the minimal schema has no payment timestamp. Top sellers count ordered quantities across all statuses. The top-five value uses historical unit prices over the same date/status population as its quantity; it is not the Paid-sales total.

The complete source tree is in [README.md](README.md). Controller/service before/after excerpts are in [docs/BACKEND_DIFF.md](docs/BACKEND_DIFF.md).

## Motion and accessibility

Tokens: `--dur-fast:120ms`, `--dur-med:240ms`, `--dur-slow:480ms`, `--ease-stamp:cubic-bezier(.2,1.3,.4,1)`, `--ease-out:cubic-bezier(.2,.8,.2,1)`.

Implemented: JS-only IntersectionObserver fade-up; 60ms child stagger capped at six delay levels; headline sequence and sign slap; once-per-view sign swing and hover wiggle; button lift/press; 900ms اتضاف label; badge/price response; drawer/backdrop and line entry/removal; timed toasts; 600ms confirmation receipt reveal, drawn check, staggered stepper; status slam/FLIP; recent-ticket pulse; −12° paid stamp; four PIN dots and wrong-PIN shake; rank rotation; count-ups; native navigation view transitions where supported. Print hides transition overlays so receipts stay clear.

Reduced motion disables animated transforms, swing, FLIP, check drawing, and count-ups; fades take 1ms. Static approved stamp/sign tilts remain. Without JavaScript, content stays visible, category chips are anchor links, cart/staff forms work natively, and the PIN remains a normal password input. Print is available through the browser; no-JS bills show that instruction.

Other accessibility: focus-visible outlines, 44px action targets, skip link, polite live regions, real field labels and error associations, semantic invoice table headers, hidden closed drawer, background `inert` while open, focus trap, Escape dismissal, and focus return after dismissal/partial replacement. Mobile navigation is a horizontally scrollable link strip below 900px. Anchor offset uses `scroll-margin-top: calc(var(--header-h) + 12px)`. Hero sign offsets become negative only at desktop; overflow is fixed at the element level rather than hidden on `html`.

## QA checklist and results

Verified 2026-12-05 with .NET SDK 8.0.428 and Chromium/Playwright. The 65 xUnit tests pass and the solution builds with zero warnings/errors. Browser QA uses a separate SQLite database and URL, producing screenshots and `results.json`; it does not submit test orders to the shop database.

The original database was backed up before the local app restart. The migration and seed backfill completed successfully: 20 menu items, 20 descriptions, zero sample orders. A before/after comparison confirmed existing menu values and order records were preserved.

- [x] 360px: Home, populated/empty Cart, Confirm, Login, Orders, Bill, Today, 404; no page-level horizontal overflow.
- [x] 768px: all eight pages, populated top sellers, single-column menu below 900px; no page-level overflow.
- [x] 1280px: all pages, approved desktop menu/staff grids and hero panel.
- [x] Live IDs, prices, descriptions, totals, counts, availability, ranks, and status values; no sample totals/orders.
- [x] Add/Increase/Decrease AJAX updates; header/bar/drawer/page totals agree; keyboard drawer trap, Escape, focus restoration.
- [x] Fetch failure falls back to native form submission.
- [x] Wrong PIN: PRG, ModelState message, red sign, shake, cleared password, four dots/keypad.
- [x] Unavailable row: طنش, strikethrough, disabled button, server rejects an edited Add request.
- [x] Invalid/empty checkout: rejects server-side and preserves cart; input/errors survive redirect; table/name limits tested.
- [x] Dine-in and takeaway checkout; confirmation privacy; empty cart state and disabled checkout.
- [x] Staff New → Preparing → Served, stale-button rejection, early-payment rejection, CloseBill-only payment, disabled Paid button.
- [x] Today's Paid revenue/count and historical top-five values; today/week/all filters and Saturday/Egypt boundaries.
- [x] No JS: menu visibility, native cart/checkout, takeaway, PIN login, every staff transition, cash close.
- [x] Reduced motion: correct final counts, no hero transforms, 1ms fades, functional drawer.
- [x] HTTP 404 stays 404 while rendering the approved error page.
- [x] Invoice print media: navigation/actions/shadows/transition snapshots hidden; white paper, readable itemized bill and paid stamp.
- [x] Antiforgery rejects missing tokens; staff redirects and logout work; no browser JS exceptions or HTTP 500s.

To repeat the optional browser checks, start a separate app with a new disposable database and port:

```bash
ConnectionStrings__DefaultConnection='Data Source=/tmp/opencode/qahwet-ahwa-qa.db' \
dotnet run --project QahwetElBah --no-launch-profile --urls http://127.0.0.1:5081
```

In another terminal, install Playwright in `qa/` (`npm install`, then `npx playwright install chromium`) and run `npm test`. `QAHWET_QA_URL`, `QAHWET_QA_PIN`, `QAHWET_QA_OUTPUT`, and `PLAYWRIGHT_CHROMIUM_EXECUTABLE` are optional overrides. Set `QAHWET_QA_DB` to that temporary database to additionally toggle/restore item 20 for the unavailable-item browser check; the suite restricts that path to a QA file under `/tmp/opencode/`. It refuses the default shop port 5080. Python 3 is used only for that optional database availability check.

## Design observations

The supplied HTML and the accompanying design-system prose disagree in several places. Fidelity to the approved pages takes precedence:

- The HTML uses menu cards in a grid, a hero statistics panel, and emoji decorations; these are retained. The prose proposes printed menu rows and no emoji.
- The HTML's 404 example has a large green sign and small red sign; the prose maps 404 to red. The exported arrangement is retained.
- The HTML uses subtle radial paper/halftone textures and a repeating tile-strip pattern implemented with CSS gradients. These original decorative patterns are retained; action fills remain flat.
- Exported section/footer signs can put more than two signs in view on a mobile screen near the footer. Their approved placement and copy are retained.
- Live menu data differs from sample export names/prices. Existing database values remain authoritative. Empty rankings show an honest empty state until orders exist.

The browser checklist validates Chromium behavior. Other browser engines, physical printers, and assistive-technology announcements have not been manually exercised.
