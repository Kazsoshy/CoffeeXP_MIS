# CoffeeXP MIS

**Coffee Shop Performance & Budget Monitoring System** — Role-based management for sales, inventory, budgets, and reporting.

## Tech stack

- **ASP.NET Core 8** (Razor Pages)
- **Entity Framework Core 8** + SQL Server
- **ASP.NET Core Identity** (roles: SuperAdmin, Admin, Manager, Barista, Accountant)
- **Chart.js** (charts), **DataTables** (tables), **Bootstrap 5**

## How to run

1. **Clone** the repository.
2. **Connection string**  
   Set `ConnectionStrings:DefaultConnection` in `appsettings.json` or User Secrets to your SQL Server instance (e.g. `Server=(localdb)\\mssqllocaldb;Database=CoffeeXP;Trusted_Connection=True;MultipleActiveResultSets=true`).
3. **Apply migrations** (if needed):
   ```bash
   dotnet ef database update
   ```
4. **Run the app**:
   ```bash
   dotnet run
   ```
5. **Open** `https://localhost:5xxx` (or the URL shown in the console).

### First login (Development only)

When running in **Development** (`ASPNETCORE_ENVIRONMENT=Development`), the app seeds a default SuperAdmin user:

- **Email:** `superadmin@coffeexp.local`
- **Password:** `SuperAdmin123!`

Use this to log in and create more users/roles. In **Production**, no default user is created; create the first SuperAdmin manually or via your deployment process.

## Roles and access

| Role        | Access summary |
|------------|----------------|
| **SuperAdmin** | Full access: users, settings, audit logs, all modules. |
| **Admin**      | Same as above except Settings; cannot assign SuperAdmin. |
| **Manager**    | Dashboard, Sales (view), Inventory, Budgets (view), Reports. |
| **Barista**    | POS, Inventory (view), My Performance. |
| **Accountant** | Reports, Sales (read-only), Inventory (view), Budgets (view). |

## Features

- **Dashboard** — Real metrics, Chart.js (sales by day, by category, top products).
- **Reports** — Date filter, sales list, pie/bar charts, CSV export.
- **Sales** — List (DataTables), Create with line items + inventory update, Edit/Delete (Admin only).
- **Products & Categories** — CRUD, audit logged.
- **Inventory** — Stock levels, low-stock filter, logs.
- **Budgets** — Create/view projections, actual vs projected.
- **User management** — Create users, assign roles; Admin cannot assign SuperAdmin.
- **Audit logs** — User/role, product/category, budget actions.
- **Password policy** — Min 8 chars, digit, upper, lower, non-alphanumeric.

## API (for charts)

Authenticated GET endpoints (cookie auth):

- `GET /api/charts/sales-by-day?days=14` — Daily sales totals.
- `GET /api/charts/sales-by-category?start=yyyy-MM-dd&end=yyyy-MM-dd` — Revenue by category.
- `GET /api/charts/top-products?limit=10&start=...&end=...` — Top products by revenue.

## Logo

Place your logo at `wwwroot/images/coffeexp-logo.png` for the navbar and sidebar. See `wwwroot/images/README.txt` if present.

## License

Internal use — CoffeeXP.
