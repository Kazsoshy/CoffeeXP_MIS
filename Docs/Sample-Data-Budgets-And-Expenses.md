# Sample Data: Budgets & Expenses (Admin Company Side)

Use this as a **manual entry guide** so you can try the Budgets and Expenses pages with realistic data and understand what they’re for.

---

## 1. Budgets – What they’re for

**Budgets** are **targets you set in advance** for a time period:

- **Projected sales** = how much revenue you *expect* to make in that period (e.g. “we aim to sell ₱150,000 this month”).
- **Projected cost** = how much you *expect* to spend in that period (e.g. “we plan to spend ₱80,000 on supplies and wages”).

The app then compares **actual** sales (from the Sales/POS data) and, on the Budgets page, shows:

- **Actual sales this month** vs **current period projected sales**
- **Budget utilization %** = (actual sales ÷ projected sales) × 100

So budgets answer: *“Did we hit our sales target for this period?”*

---

### 1.1 Budgets – Fields on Create

| Field | Meaning |
|-------|--------|
| **Period type** | Label for the period: Monthly, Quarterly, or Yearly. |
| **Start date** | First day of the budget period. |
| **End date** | Last day of the budget period. Today must fall between start and end for this budget to be “current.” |
| **Projected sales** | Target revenue (₱) for that period. |
| **Projected cost** | Target spending (₱) for that period. |

---

### 1.2 Budgets – Sample entries to type in

**Example 1 – This month (Monthly)**  
Use dates for the **current month** (e.g. if today is March 2026):

| Field | Value |
|-------|--------|
| Period type | **Monthly** |
| Start date | **2026-03-01** |
| End date | **2026-03-31** |
| Projected sales | **120000** |
| Projected cost | **65000** |

**Example 2 – Next quarter (Quarterly)**

| Field | Value |
|-------|--------|
| Period type | **Quarterly** |
| Start date | **2026-04-01** |
| End date | **2026-06-30** |
| Projected sales | **380000** |
| Projected cost | **200000** |

**Example 3 – Full year (Yearly)**

| Field | Value |
|-------|--------|
| Period type | **Yearly** |
| Start date | **2026-01-01** |
| End date | **2026-12-31** |
| Projected sales | **1500000** |
| Projected cost | **800000** |

After saving, go to **Budgets → Index**. The card “Current period projected sales” will show the **projected sales** of the budget whose start/end dates **include today**. “Budget utilization (this month)” = (actual sales this month ÷ that projected sales) × 100%.

---

## 2. Expenses – What they’re for

**Expenses** are **actual outflows of money** you record (rent, supplies, utilities, wages, etc.). They are **not** the same as:

- **Sales** = money coming *in* from customers.
- **Inventory/restock** = stock movements (you can track cost separately there).

Expenses answer: *“What did we spend on running the business, and when?”*  
They are used for reporting, profit/loss, and comparing to **projected cost** in budgets.

---

### 2.1 Expenses – Fields on Create

| Field | Meaning |
|-------|--------|
| **Expense name** | Short description (e.g. “March rent”, “Coffee beans batch #2”). |
| **Amount** | Amount in ₱ (e.g. 5000.00). |
| **Expense date** | Date the expense occurred (or the date you’re recording it for). |
| **Category** | Optional grouping (e.g. Rent, Supplies, Utilities, Wages). |
| **Notes** | Optional extra detail. |

---

### 2.2 Expenses – Sample entries to type in

**Example 1 – Rent**

| Field | Value |
|-------|--------|
| Expense name | **March 2026 shop rent** |
| Amount | **25000** |
| Expense date | **2026-03-01** (or today) |
| Category | **Rent** |
| Notes | **Monthly rent for main branch** |

**Example 2 – Supplies**

| Field | Value |
|-------|--------|
| Expense name | **Coffee beans – 10 kg** |
| Amount | **8500** |
| Expense date | **2026-03-05** |
| Category | **Supplies** |
| Notes | **Arabica blend, supplier A** |

**Example 3 – Utilities**

| Field | Value |
|-------|--------|
| Expense name | **Electricity bill March** |
| Amount | **4200** |
| Expense date | **2026-03-15** |
| Category | **Utilities** |
| Notes | **Meralco** |

**Example 4 – Wages / labor**

| Field | Value |
|-------|--------|
| Expense name | **Part-time barista – 2nd week March** |
| Amount | **6000** |
| Expense date | **2026-03-14** |
| Category | **Wages** |
| Notes | **Extra shift coverage** |

**Example 5 – Equipment / maintenance**

| Field | Value |
|-------|--------|
| Expense name | **Espresso machine servicing** |
| Amount | **3500** |
| Expense date | **2026-03-10** |
| Category | **Maintenance** |
| Notes | **Quarterly maintenance** |

**Example 6 – Other**

| Field | Value |
|-------|--------|
| Expense name | **Permits and licenses renewal** |
| Amount | **1500** |
| Expense date | **2026-03-01** |
| Category | **Other** |
| Notes | **Barangay and business permit** |

**Example 7 – Minimal (name + amount + date only)**

| Field | Value |
|-------|--------|
| Expense name | **Misc supplies** |
| Amount | **1200** |
| Expense date | **(today’s date)** |
| Category | *(leave blank)* |
| Notes | *(leave blank)* |

After saving, go to **Expenses → Index** to see the list (date, name, category, amount, notes).

---

## 3. How they fit together (company admin)

- **Budgets** = “We *plan* to make ₱X in sales and spend ₱Y in costs for this period.”
- **Sales (POS/Transactions)** = “We *actually* made ₱Z in revenue.”  
  → Budgets Index compares Z to X (current period projected sales & utilization).
- **Expenses** = “We *actually* spent ₱W on rent, supplies, etc.”  
  → You can compare W to **projected cost** in your head or in reports; the system uses projected sales vs actual sales on the Budgets page.

So: **Budgets** = targets; **Expenses** = real spending you record. Both help you see if the company is on track.
