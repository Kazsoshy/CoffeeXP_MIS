# Multi-Tenant SaaS Architecture — CoffeeXP MIS

This document describes the multi-tenant data isolation implemented for the Coffee Shop MIS platform.

## 1. Database Schema Changes

### New table: `Businesses`

| Column               | Type           | Description                    |
|----------------------|----------------|--------------------------------|
| business_id          | int (PK)       | Primary key                    |
| business_name        | nvarchar(200)  | Coffee shop / company name    |
| subscription_status  | nvarchar(50)   | e.g. Active, Trial, Suspended |
| created_at           | datetime2(0)   | Creation timestamp            |

### Modified: `AspNetUsers` (ApplicationUser)

| Column      | Type        | Description |
|-------------|-------------|-------------|
| BusinessId  | int (nullable, FK → Businesses) | Null for Super Admin; required for Admin, Manager, Barista, Accountant |

### Operational tables — added `business_id` (FK → Businesses)

All of the following tables include `BusinessId` (non-nullable except where noted) for tenant isolation:

- **Categories** — `BusinessId` (required)
- **Products** — `BusinessId` (required)
- **Inventory_Items** — `BusinessId` (required)
- **Sales** — `BusinessId` (required)
- **Sale_Details** — no direct column; isolated via `Sales.BusinessId`
- **Expenses** — `BusinessId` (required)
- **Budgets** — `BusinessId` (required)
- **Audit_Logs** — `BusinessId` (nullable for platform/Super Admin actions)
- **Stock_Requests** — `BusinessId` (required)
- **Inventory_Logs** — `BusinessId` (required)
- **Sales_Archive** — `BusinessId` (required)
- **Sale_Details_Archive** — `BusinessId` (required)
- **Inventory_Logs_Archive** — `BusinessId` (required)

`Product_Ingredients` and `Sale_Details` are isolated through their parent entities (Product, Sale), which have `BusinessId`.

## 2. Foreign Key Relationships

```
Businesses (1) ─────────┬── (*) AspNetUsers (BusinessId, nullable for Super Admin)
                        ├── (*) Categories
                        ├── (*) Products
                        ├── (*) Inventory_Items
                        ├── (*) Sales
                        ├── (*) Expenses
                        ├── (*) Budgets
                        ├── (*) Stock_Requests
                        ├── (*) Inventory_Logs
                        ├── (*) Audit_Logs (nullable)
                        ├── (*) Sales_Archive
                        ├── (*) Sale_Details_Archive
                        └── (*) Inventory_Logs_Archive
```

All FKs to `Businesses` use `OnDelete(DeleteBehavior.Restrict)` so a business cannot be deleted while it has data.

## 3. Data Access Rules

| Role         | BusinessId   | Access |
|-------------|--------------|--------|
| Super Admin | null         | Platform-wide; can create businesses and Admins; view platform analytics; no automatic tenant filter |
| Admin       | set          | Only data where `business_id = current_user.business_id`; manage users and data for their business |
| Manager     | set          | Only data for their business |
| Barista     | set          | Only data for their business |
| Accountant  | set          | Only data for their business |

## 4. Example Queries (Enforcing Business Isolation)

Queries are automatically filtered by the current user’s `BusinessId` via EF Core global query filters. Conceptually:

```sql
-- Sales for current user's business only (when not Super Admin)
SELECT * FROM Sales
WHERE business_id = @current_user_business_id;

-- Categories for current tenant
SELECT * FROM Categories
WHERE is_active = 1 AND business_id = @current_user_business_id;

-- Products for current tenant
SELECT * FROM Products
WHERE is_active = 1 AND business_id = @current_user_business_id;
```

In code you use normal LINQ; the filter is applied by the DbContext:

```csharp
// All of these are automatically scoped to current tenant (when user has a BusinessId)
var sales = await _db.Sales.Where(s => s.SaleDate >= start).ToListAsync();
var categories = await _db.Categories.ToListAsync();
var products = await _db.Products.Include(p => p.Category).ToListAsync();
```

To bypass the filter (Super Admin only, or specific admin tooling), use:

```csharp
var allBusinesses = await _db.Businesses.IgnoreQueryFilters().ToListAsync();
// Or for a specific entity set:
var allSales = await _db.Sales.IgnoreQueryFilters().Where(...).ToListAsync();
```

## 5. Backend Logic: Tenant Filtering

### 5.1 Tenant provider

- **Interface:** `Services/ITenantProvider`
- **Implementation:** `Services/TenantProvider`  
  - Reads `BusinessId` from the current user’s claims (no DB call per request).
- **Claim:** `http://schemas.coffeexp.com/claims/business_id`  
  - Set when the user signs in via `ApplicationUserClaimsPrincipalFactory`.

### 5.2 DbContext and query filters

- **ApplicationDbContext** is resolved with `ITenantProvider` and stores `_currentBusinessId` for the request.
- **Global query filters** are applied in `OnModelCreating` for all tenant-scoped entities:
  - `_currentBusinessId == null || x.BusinessId == _currentBusinessId`
  - Super Admin: `_currentBusinessId == null` → no tenant filter (sees all).
  - Other roles: `_currentBusinessId` set → only that business’s data.

### 5.3 Setting BusinessId on new entities

- In `SaveChanges` / `SaveChangesAsync`, `SetTenantIdOnAddedEntities()` runs before the base save.
- For any **Added** entity that has a `BusinessId` (or nullable `BusinessId` for AuditLog) and it is still 0/null, it is set to `_currentBusinessId` when the current user is tenant-scoped.
- So Admins (and other tenant users) do not need to set `BusinessId` manually when creating Categories, Products, Sales, etc.

### 5.4 Registration (Program.cs)

- `ITenantProvider` and `TenantProvider` are registered (scoped).
- `ApplicationDbContext` is registered with a factory that injects `DbContextOptions<ApplicationDbContext>` and `ITenantProvider`.
- `IUserClaimsPrincipalFactory<ApplicationUser>` is overridden with `ApplicationUserClaimsPrincipalFactory` so the BusinessId claim is added at sign-in.

## 6. Preventing Cross-Business Access

1. **Query filters** — All reads through the DbContext for tenant-scoped sets are filtered by `BusinessId` when the user has a business.
2. **No shared BusinessId** — Tenant users never receive a different `BusinessId` in their claims; it comes from their `ApplicationUser.BusinessId` at login.
3. **Writes** — New entities get `BusinessId` from `SetTenantIdOnAddedEntities()` when the user is tenant-scoped; updates are limited to entities already in the filtered set.
4. **Super Admin** — Only users with `BusinessId == null` and role Super Admin have unfiltered access; use sparingly and only for platform operations.

## 7. Best Practices

- **Always use the same DbContext per request** — Resolved from DI so `_currentBusinessId` is consistent.
- **Avoid raw SQL without tenant filter** — If you use `FromSqlRaw`, include `business_id = @current_business_id` (or equivalent) or use a context that has the tenant set.
- **Super Admin UI** — When listing or editing data for a specific business, pass or select a business and use `.IgnoreQueryFilters()` plus an explicit `Where(x => x.BusinessId == selectedBusinessId)` so you never accidentally show mixed tenants.
- **Creating Admin users** — When a Super Admin creates an Admin, set `ApplicationUser.BusinessId` to the chosen business so they are tenant-scoped.
- **Migrations** — For existing databases, add `Businesses`, add `BusinessId` columns (nullable if needed), insert a default business, backfill existing rows, then make columns non-nullable where required.
- **Testing** — In tests, either mock `ITenantProvider` with a fixed `BusinessId` or use an in-memory context without filters to isolate tests.

## 8. Files Touched (Summary)

- **Models:** `Business.cs` (new), `ApplicationUser.cs`, `Category.cs`, `Product.cs`, `InventoryItem.cs`, `Sale.cs`, `Expense.cs`, `Budget.cs`, `AuditLog.cs`, `StockRequest.cs`, `InventoryLog.cs`, `SaleArchive.cs`, `SaleDetailArchive.cs`, `InventoryLogArchive.cs`
- **Data:** `ApplicationDbContext.cs` (DbSet Business, constructor with ITenantProvider, query filters, FK configuration, SetTenantIdOnAddedEntities)
- **Services:** `ITenantProvider.cs`, `TenantProvider.cs`, `ApplicationUserClaimsPrincipalFactory.cs`
- **Program.cs:** Tenant and DbContext registration, custom claims factory

## 9. Migration and Post-Migration Steps

1. **Run the migration**:
   ```bash
   dotnet ef database update --context ApplicationDbContext
   ```
   The migration `AddMultiTenantBusinessAndBusinessId` creates the `Businesses` table, inserts one row (BusinessId = 1, name "Default Business"), adds `BusinessId` to all operational tables and AspNetUsers (nullable), and sets existing rows' BusinessId to 1 via default.

2. **Super Admin** — Keep `BusinessId = null` for the Super Admin user(s). The seed in Program.cs does not set BusinessId, so the default Super Admin remains platform-level.

3. **Admin creation** — When Super Admin creates an Admin user, set `user.BusinessId = selectedBusinessId` (e.g. from a dropdown of Businesses) and assign the Admin role. Create a Businesses management page if needed (Super Admin: create businesses, then create Admins per business).

4. **Existing users** — After migration, existing non–Super Admin users have no BusinessId (null). Assign them to a business (e.g. BusinessId = 1) via SQL or an admin tool, or they will not get the tenant claim and will effectively see no data until assigned.
