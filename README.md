# QuickBite – Food Ordering Backend API

QuickBite is a REST API for a food ordering platform. Admins onboard restaurants, restaurant managers run their menus and orders, and customers browse, order, track and cancel.

**Tech:** .NET 10 · ASP.NET Core Web API (controllers) · EF Core 10 · PostgreSQL 17 (Docker) · xUnit · Testcontainers · Scalar (API explorer UI)

---

## 1. Run it from a fresh clone

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (or Rancher Desktop), running

### Option A – everything in Docker (one command)

```bash
docker compose up --build
```

- API: http://localhost:8080
- Interactive API explorer: **http://localhost:8080/scalar**

### Option B – database in Docker, API with `dotnet run` (best for development and debugging)

```bash
docker compose up -d db                       # PostgreSQL on localhost:5433
dotnet run --project src/QuickBite.Api        # API on http://localhost:5109
```

- Interactive API explorer: **http://localhost:5109/scalar**

### What happens on startup
1. The API applies every pending **EF Core migration**: it creates the database the first time and upgrades it after that.
2. If the database has no restaurants yet, it adds **sample data**:

| Id | Restaurant | City | Open? | Dishes |
|---|---|---|---|---|
| 1 | Spice Garden | Delhi | ✅ | 1–6 (6 = Mango Lassi, *unavailable*) |
| 2 | Bombay Bites | Mumbai | ✅ | 7–10 |
| 3 | Chennai Tiffins | Chennai | ❌ closed | 11–12 |
| 4 | Delhi Darbar | Delhi | ❌ closed | 13 |

Customers 1–3: Aarav Sharma, Priya Nair, Rohan Mehta.

### Try every user story
Open [`src/QuickBite.Api/QuickBite.Api.http`](src/QuickBite.Api/QuickBite.Api.http) in Visual Studio, Rider or VS Code (with the *REST Client* extension) and run the requests from top to bottom. It covers every story (US-01 to US-16), including the failure cases. If you use Option A, change `@host` to `http://localhost:8080`.

### Reset the database
```bash
docker compose down -v      # -v deletes the data volume
```

---

## 2. Run the tests

```bash
dotnet test
```

Docker must be running. The integration tests start their own throw-away PostgreSQL container with **Testcontainers**, so they never touch your development database.

| Kind | Folder | What it covers |
|---|---|---|
| Unit | `tests/QuickBite.Tests/Unit` | Delivery fee and line totals, order status rules, request validation rules |
| Integration | `tests/QuickBite.Tests/Integration` | The real API over HTTP (`WebApplicationFactory`) against real PostgreSQL, one or more tests per story |

Run only one kind: `dotnet test --filter "FullyQualifiedName~Unit"` (or `~Integration`).

---

## 3. Design

### Project structure

```
QuickBite.slnx
├─ docker-compose.yml                 PostgreSQL (+ the API, optional)
├─ src/QuickBite.Api
│  ├─ Controllers/    HTTP only: routes, status codes. No business logic, no try/catch.
│  ├─ Services/       Business rules for each area (restaurants, dishes, customers, orders) + pricing
│  ├─ Entities/       Database tables as C# classes. Order owns its own status rules.
│  ├─ Dtos/           Request/response shapes + validation attributes (the 400 rules)
│  ├─ Data/           DbContext (table setup), Migrations, SeedData
│  ├─ Common/         PagedResult<T> + paging extension, domain exceptions, GlobalExceptionHandler
│  └─ Program.cs      Wiring: DI, database, error handling, OpenAPI
└─ tests/QuickBite.Tests
   ├─ Unit/
   └─ Integration/
```

### How a request flows

```
HTTP request
  → [ApiController] validates the DTO automatically  ──invalid──► 400 ValidationProblemDetails
  → Controller calls one Service method
  → Service checks business rules, uses EF Core DbContext  ──throws domain exception──┐
  → returns a response DTO → 200 / 201                                                │
                                                     GlobalExceptionHandler ◄─────────┘
                                                     NotFound → 404, Conflict → 409,
                                                     BusinessRule → 422, anything else → 500
```

### Why it is split this way
- **One API project with folders, not many projects.** The domain is small. A single project keeps the code easy to navigate and to explain, and the folders still separate the concerns (HTTP, business rules, data).
- **Thin controllers, logic in services.** Controllers only map HTTP to a service call. Business rules live in services, so they are easy to find and test.
- **No repository layer.** EF Core's `DbContext` already provides the repository and unit-of-work patterns. Another layer on top would only add code.
- **Rules that belong to an order live on the `Order` entity.** `MoveTo` and `Cancel` hold the lifecycle rules, so they can be unit tested without a database.
- **Pricing is a pure static class** (`OrderPricing`), so it is unit tested with the assignment's worked examples.
- **Validation is declarative.** Data annotations on DTOs (plus `IValidatableObject` for "no duplicate dish") handle every 400 case before any database work.
- **One global exception handler** (`IExceptionHandler`) turns domain exceptions into RFC 7807 `ProblemDetails` responses.

### How the key business rules are met

| Rule | How |
|---|---|
| An order is a financial record | `OrderItem` stores a **copy** of the dish name and unit price, plus the line total. `Order` stores subtotal, delivery fee and total. None of these are recalculated later, so editing a dish never changes a past order. |
| Order history is permanent | There are no delete endpoints. All foreign keys use `DeleteBehavior.Restrict`, so the database refuses to delete a customer, restaurant or dish that past orders refer to. Dishes are only switched off (`IsAvailable`). |
| Money in INR, 2 decimals | `decimal` in C#, `numeric(10,2)` in PostgreSQL. |
| Paging everywhere | Generic `PagedResult<T>` and `IQueryable<T>.ToPagedResultAsync(page, pageSize)`, used by all 3 list endpoints. `pageSize` is 1–100 (default 10). |
| Delivery fee is configurable | `appsettings.json` → `"DeliveryFee": { "Fee": 40, "FreeDeliveryThreshold": 500 }`, bound to `DeliveryFeeOptions`. It can also be overridden with environment variables such as `DeliveryFee__Fee=30`. |
| Unique email in any case | Emails are stored in lower case, there is a unique index on the column, and duplicates return 409. If two sign-ups race, the unique-index error is also mapped to 409. |
| View order efficiently (US-11 AC3) | One LINQ projection loads the order, restaurant name, customer name and all items in **one SQL query**. There is no separate query per dish. |
| Structured logging | `ILogger<T>` message templates: `Order {OrderId} placed by customer {CustomerId}...`, `Order {OrderId} status changed from {OldStatus} to {NewStatus}`, and unexpected errors in the exception handler. |
| Testable time | `TimeProvider` is injected instead of calling `DateTime.UtcNow` directly. |

### Error convention (400 vs 422)

| Status | Used when | Examples |
|---|---|---|
| **400** Bad Request | The request itself is wrong, which **can be told from the request alone** | missing/over-long fields, price ≤ 0 or > 10,000, bad email/phone, unsupported `sortBy`, 0 or > 20 dishes, quantity outside 1–10, the same dish twice, missing cancellation reason |
| **404** Not Found | The restaurant, dish, customer or order does not exist | `GET /api/orders/99999` |
| **409** Conflict | Clashes with current data or state | duplicate email, skipping or reversing a status, changing a Delivered/Cancelled order, cancelling a non-Placed order |
| **422** Unprocessable | The request is well formed but a **business rule blocks it, which is only known after looking up data** | restaurant closed; dish unavailable or from another restaurant (the response's `problems` list names each dish) |

All errors use the standard `ProblemDetails` JSON format (`title`, `status`, `detail`, and `errors`/`problems` where relevant).

Order of checks when placing an order: 400 (request shape) → 404 (customer, restaurant) → 422 (restaurant closed) → 422 (dish problems). A rejected order is never saved.

---

## 4. API endpoints

| Story | Method & route |
|---|---|
| US-01 Onboard a restaurant | `POST /api/restaurants` |
| US-02 Browse restaurants | `GET /api/restaurants?city=&isOpen=&sortBy=name\|joinedAt&sortDirection=asc\|desc&page=&pageSize=` |
| US-03 View a restaurant | `GET /api/restaurants/{id}` |
| US-04 Open or close | `PATCH /api/restaurants/{id}/open-status` `{ "isOpen": true }` |
| US-05 Add a dish | `POST /api/restaurants/{id}/dishes` |
| US-06 Edit a dish | `PUT /api/restaurants/{id}/dishes/{dishId}` |
| US-07 Take a dish off sale | `PATCH /api/restaurants/{id}/dishes/{dishId}/availability` `{ "isAvailable": false }` |
| US-08 Browse a menu | `GET /api/restaurants/{id}/dishes?category=&maxPrice=&availableOnly=&vegetarianOnly=&sortBy=price\|name&sortDirection=&page=&pageSize=` |
| US-09 Sign up | `POST /api/customers` (and `GET /api/customers/{id}`) |
| US-10 Place an order | `POST /api/orders` |
| US-11 View an order | `GET /api/orders/{id}` |
| US-12 Order history | `GET /api/customers/{id}/orders?status=&page=&pageSize=` |
| US-13 Move an order forward | `PATCH /api/orders/{id}/status` `{ "status": "Preparing" }` |
| US-14 / US-16 Cancel an order | `POST /api/orders/{id}/cancel` `{ "reason": "..." }` |

Enum values in JSON and query strings: categories `Starter`, `MainCourse`, `Dessert`, `Beverage`; statuses `Placed`, `Preparing`, `OutForDelivery`, `Delivered`, `Cancelled`.

---

## 5. Sprint 2 – upgrading a live database

Sprint 2 was treated as a change to a system already in production, so it adds **new migrations**. The `InitialCreate` migration was never edited:

| Migration | Change | Existing data |
|---|---|---|
| `InitialCreate` | Sprint 1 schema | – |
| `AddDishIsVegetarian` (US-15) | `Dishes.IsVegetarian boolean NOT NULL DEFAULT false` | All existing dishes become *not vegetarian*. No data is lost. |
| `AddOrderCancellationReason` (US-16) | `Orders.CancellationReason varchar(250) NULL`, `Orders.CancelledAt timestamptz NULL` | Orders cancelled earlier stay valid, with no reason or time. |

The upgrade happens automatically when the API starts. You can also run it by hand:

```bash
dotnet tool restore
dotnet tool run dotnet-ef database update -p src/QuickBite.Api
```

---

## 6. Assumptions
- Out of scope, as the brief says: login and authentication, payments, delivery tracking, notifications, reviews and any UI. Because there is no login, "my restaurant" and "my orders" are given by ids in the URL or body.
- The restaurant manager's status endpoint only moves orders forward. Cancelling is done only through the customer's cancel endpoint, so asking the status endpoint for `Cancelled` returns 409.
- A dish id that does not exist at all is reported in the 422 `problems` list, together with dishes from another restaurant and unavailable dishes.
- City filtering ignores upper and lower case.
- On the very first start, EF Core logs one `fail` line while it checks for the `__EFMigrationsHistory` table. This is normal and harmless.
