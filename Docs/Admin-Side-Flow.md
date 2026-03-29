# Admin Side (Company) – Flow & Page Purposes

This document describes the **Admin** role experience: the company/business administrator who runs day-to-day operations for one business (products, sales, inventory, team, billing, reports).

---

## Are we done on the admin side?

**Short answer:** The **core flows** you asked to polish are done: **Products**, **Categories**, **Inventory** (including Inventory items), and **Billing (Checkout)**. Those pages now have consistent layout (page-container, page-header, cards), labels with spaces, no duplicate labels, proper button spacing, and status/table styling where applicable.

**Optional next steps** (if you want the same polish everywhere):

- **Products:** Create, Delete, Ingredients (we did Index, Edit, Details).
- **Categories:** Create, Delete (we did Index, Edit, Details).
- **Sales / Sale details:** Index, Create, Edit, Details, Delete.
- **Team (Admin/Users):** Index, Create, Edit, Details, Edit Roles, Reset password.
- **Billing:** Index (subscription status & plan cards).
- **Operations:** Expenses, Budgets, Reports.
- **System:** Admin Dashboard, Audit Logs, Archive job, View archive.

You can treat the current state as “done” for the admin side and only revisit these others when you want the same UI treatment.

---

## Admin sidebar structure (what the Admin sees)

When logged in as **Admin**, the sidebar is grouped as:

1. **Dashboard**
2. **Management** – Products, Categories, Sales, Team, Billing
3. **Operations** – Inventory, Inventory items, Budgets (Expenses are Accountant-only.)
4. **Reports** – Reports & Analytics
5. **System** – Audit Logs, Archive job, View archive

---

## Flow by area: what each page does

### 1. Dashboard

| Page | Purpose |
|------|--------|
| **Admin/Dashboard** | Entry point for the company admin. Shows: today’s sales, total products, low-stock count, team size; quick links to Products, Inventory, Team; optional charts and low-stock alert. |

---

### 2. Management

| Page | Purpose |
|------|--------|
| **Products/Index** | List all (active) products with name, price, category; filter archived; actions: Ingredients, Edit, Details, Archive. |
| **Products/Create** | Add a new product: name, price, category. |
| **Products/Edit** | Change product name, price, or category. |
| **Products/Details** | View product name, price, category (read-only). |
| **Products/Delete** | Soft-delete (archive) a product; can be restored from “View archived”. |
| **Products/Ingredients** | Define recipe: which inventory items and quantities make up this product. |
| **Categories/Index** | List categories; toggle active/archived; Edit, Details, Archive. |
| **Categories/Create** | Add a new category (name). |
| **Categories/Edit** | Change category name. |
| **Categories/Details** | View category name (read-only). |
| **Categories/Delete** | Archive a category (or permanent delete if no products use it). |
| **Sales/Index** | List sales (transactions); view details, edit/void where allowed. |
| **Sales/Create** | Record a new sale (e.g. from POS or manual entry). |
| **Sales/Edit** | Edit sale header (e.g. date, notes). |
| **Sales/Details** | View sale and its line items (Sale details). |
| **Sales/Delete** | Void/delete a sale (restricted roles). |
| **SaleDetails/** | Line-item level: create/edit/delete sale line items (products, qty, price). |
| **Admin/Users/Index** | List users in the company (Team): roles, status; Create, Edit, Details, Edit roles, Reset password, deactivate. |
| **Admin/Users/Create** | Add a new team member (email, name, role, etc.). |
| **Admin/Users/Edit** | Edit user profile (name, phone, etc.). |
| **Admin/Users/Details** | View user details. |
| **Admin/Users/EditRoles** | Change which roles a user has. |
| **Admin/Users/ResetPassword** | Set a new password for a user. |
| **Billing/Index** | Subscription status, current plan, trial/subscription end dates; upgrade options (plan cards); billing/payment history. |
| **Billing/Checkout** | Confirm plan (Plan, Price, Max users) and proceed to payment; one “Proceed to payment” step then redirect to PayMongo. |

---

### 3. Operations

| Page | Purpose |
|------|--------|
| **Inventory/Index** | View stock levels for all inventory items; stats (total items, low stock count, inventory value); Restock, Request stock, My requests, Manage inventory items; filter low-stock only. |
| **Inventory/Restock** | Record “Stock IN”: select item, quantity, notes; increases current stock and logs the movement. |
| **Inventory/RequestStock** | Submit a restock request (item, quantity, notes) for manager approval. |
| **Inventory/MyStockRequests** | List your requests and their status (Pending, Approved, Rejected). |
| **Inventory/Logs** | History of inventory changes (who, when, what, quantity). |
| **InventoryItems/Index** | Master list of raw ingredients/materials: name, unit, current stock, reorder level, unit cost, status (OK / Low stock); Edit, Details, Delete. |
| **InventoryItems/Create** | Add a new inventory item (name, unit, reorder level, unit cost). |
| **InventoryItems/Edit** | Edit item details. |
| **InventoryItems/Details** | View item (read-only). |
| **InventoryItems/Delete** | Permanently remove an inventory item (if not used in recipes). |
| **Budgets/Index** | List budgets (e.g. by period or category). |
| **Budgets/Create** | Create a new budget. |
| **Expenses/Index** | List expenses. |
| **Expenses/Create** | Record an expense. |

---

### 4. Reports

| Page | Purpose |
|------|--------|
| **Reports/Index** | Reports & analytics: sales, inventory, or other business reports (role-based). |

---

### 5. System (admin-visible)

| Page | Purpose |
|------|--------|
| **Admin/AuditLogs/Index** | View audit trail of important actions in the system. |
| **Admin/ArchiveJob** | Run or manage the archive job (e.g. moving old data to archive). |
| **Admin/ViewArchive** | Browse or search archived data. |

---

## End-to-end flows (how pages connect)

- **Menu setup:** Categories (Create/Edit) → Products (Create/Edit) → Products/Ingredients (link items to products).
- **Stock:** InventoryItems (define items) → Inventory (view/restock or request) → Inventory/Logs (history).
- **Selling:** Products + Inventory (for recipes) → POS or Sales/Create → Sales/Details (line items).
- **Subscription:** Billing/Index (see status, choose plan) → Billing/Checkout (confirm & pay) → redirect to PayMongo.
- **Team:** Admin/Users (Create, Edit, EditRoles, Reset password) to manage who can do what in the company.

This is the full admin-side flow and what each page is for.
