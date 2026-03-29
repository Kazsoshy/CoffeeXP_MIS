# CoffeeXP – Role-Based Access & Module Roadmap

## 1. What Exists vs What’s Missing

| Module / Feature | Super Admin | Admin | Manager | Barista | Accountant | Status |
|------------------|-------------|-------|---------|---------|------------|--------|
| **Dashboard** | ✓ | ✓ | → Reports | — | → Reports | ✓ Done |
| **POS (Sales Transactions)** | — | — | — | ✓ | ✗ No access | ✓ Done |
| **Products (CRUD)** | ✓ | ✓ | ✗ | ✗ | ✗ | ✓ Done |
| **Categories (CRUD)** | ✓ | ✓ | ✗ | ✗ | ✗ | ✓ Done |
| **Sales (View/List)** | ✓ | ✓ | ✓ | — | ✓ Read-only | ✓ Done |
| **Sales (Create/Edit/Delete)** | ✓ | ✓ | ✓ | — | ✗ | ⚠ Restrict Accountant |
| **Reports & Analytics** | ✓ | ✓ | ✓ | ✗ | ✓ | ✓ Done |
| **User Management** | ✓ (all) | ✓ (no SuperAdmin) | ✗ | ✗ | ✗ | ✓ Done |
| **Inventory (view levels)** | ✓ | ✓ | ✓ | ✓ | ✓ | ❌ Add module |
| **Inventory (logs/history)** | ✓ | ✓ | ✓ | — | ✓ | ❌ Add module |
| **Budgets (set projections)** | ✓ | ✓ | ✗ | ✗ | ✗ | ❌ Add module |
| **Budgets (view / compare)** | ✓ | ✓ | ✓ | ✗ | ✓ | ❌ Add module |
| **Performance / Barista stats** | ✓ | ✓ | ✓ | ✓ (own only) | ✗ | ❌ Add “My Performance” |
| **Audit Logs** | ✓ | ✓ View | ✗ | ✗ | ✗ | ❌ Add module |
| **System Settings** | ✓ | ✗ | ✗ | ✗ | ✗ | ❌ Add placeholder |

---

## 2. Recommended Sidebar by Role

### Super Admin
- **Dashboard**
- **Management:** Products, Categories, Sales, **Users**
- **Inventory** (view + logs)
- **Budgets** (set & view)
- **Reports & Analytics**
- **System:** **Settings**, **Audit Logs**

### Admin
- **Dashboard**
- **Management:** Products, Categories, Sales, **Users** (no SuperAdmin management)
- **Inventory** (view + logs)
- **Budgets** (set & view)
- **Reports & Analytics**
- **Audit Logs** (view only)

### Manager
- **Dashboard** (operational summary)
- **Sales** (view/list)
- **Inventory** (view levels + turnover)
- **Budgets** (view only – compare actual vs projected)
- **Reports & Analytics** (daily/weekly/monthly, performance)

### Barista
- **Point of Sale**
- **Inventory** (view stock levels only)
- **My Performance** (own sales summary – optional)

### Accountant
- **Reports & Analytics** (sales, financial, budget, inventory cost)
- **Sales** (read-only list)
- **Inventory** (view for cost/expense context)
- **Budgets** (view only – budget utilization)

---

## 3. What Each Role CAN and CANNOT Do

### Super Admin
- **Can:** Manage Admin accounts; configure system settings and permissions; manage all user roles; view all reports; view audit logs; full access to Budgets, Inventory, Products, Categories, Sales, Users.
- **Cannot:** Use POS (no selling).

### Admin
- **Can:** Manage users (except SuperAdmin) and assign roles; manage products and categories; set budget projections; access Sales, Inventory, Budgets, Reports; view audit logs.
- **Cannot:** Manage SuperAdmin accounts; change system-wide settings; use POS.

### Manager
- **Can:** View daily/weekly/monthly sales reports; view barista performance; view inventory turnover; view budgets and compare actual vs projected; view dashboards and reports.
- **Cannot:** Create/edit sales (use POS for that); manage users, products, or categories; set budgets; access audit logs or settings.

### Barista
- **Can:** Use POS only to record sales; view menu (products) and pricing in POS; view current inventory levels (read-only); optionally view own sales performance.
- **Cannot:** View financial or budget reports; manage users, products, or categories; create sales outside POS; access Reports, Budgets, or Audit Logs.

### Accountant
- **Can:** View sales (read-only), financial reports, inventory costs, budget utilization, profit margins; generate accounting/finance reports.
- **Cannot:** Create or edit sales; modify products or categories; use POS; manage users; set budgets; access Settings or Audit Logs (unless you later grant view-only).

---

## 4. Implementation Checklist

- [ ] **Inventory module** – Index (stock levels + optional logs). Roles: Barista (stock only), Manager, Admin, SuperAdmin, Accountant.
- [ ] **Budgets module** – Index + Create. Create: Admin, SuperAdmin. View: Manager, Accountant, Admin, SuperAdmin.
- [ ] **Audit Logs** – Index (view). SuperAdmin, Admin (view).
- [ ] **Settings** – Placeholder page. SuperAdmin only.
- [ ] **My Performance** – Barista: view own sales summary (optional).
- [ ] **Sales CRUD** – Restrict: Accountant can only Index/Details (read-only); no Create/Edit/Delete for Accountant.
- [ ] **Sidebar** – Update for all roles per section 2.
- [ ] **User Management** – Ensure Admin cannot assign or edit SuperAdmin; SuperAdmin can manage Admins.

---

## 5. Next Steps (Order of Work)

1. Add **Inventory** (Index + optional logs) and authorize by role.
2. Add **Budgets** (Index + Create) and authorize by role.
3. Add **Audit Logs** (Index) and **Settings** (placeholder).
4. Add **My Performance** for Barista (optional).
5. Restrict **Sales** Create/Edit/Delete from Accountant; ensure SaleDetails follow same rule.
6. Update **sidebar** in `_Layout.cshtml` to match section 2.
7. (Optional) Add audit logging when sensitive actions are performed (e.g. user role change, budget create).
