# CoffeeXP MIS - Implementation Roadmap
## Step-by-Step Guide to Implement Missing Subsystem Modules

---

## TABLE OF CONTENTS
1. [Phase 1: Operational Processing Reports](#phase-1-operational-processing-reports)
2. [Phase 2: Enhanced Budget Monitoring](#phase-2-enhanced-budget-monitoring)
3. [Phase 3: Performance Monitoring](#phase-3-performance-monitoring)
4. [Phase 4: Departmental Processing Reports](#phase-4-departmental-processing-reports)
5. [Phase 5: Summary & Trend Reports](#phase-5-summary--trend-reports)

---

## PHASE 1: OPERATIONAL PROCESSING REPORTS
**Objective:** Add real-time operational dashboards and KPI tracking

### Step 1.1: Add OperationalLog Model

**File:** `Models/OperationalLog.cs`

This tracks real-time operational events (sales, stock movements, etc.)

```csharp
using System.ComponentModel.DataAnnotations;

namespace CoffeeXP_MIS.Models;

/// <summary>
/// Tracks operational events (sales completed, stock checked, etc.) for real-time monitoring.
/// Separate from AuditLog which tracks system changes.
/// </summary>
public sealed class OperationalLog
{
    public int OperationalLogId { get; set; }
    public int BusinessId { get; set; }
    public Business? Business { get; set; }

    /// <summary>Type of operational event: Sale, StockAdjustment, LowStock, Restock, etc.</summary>
    [Required, MaxLength(50)]
    public string EventType { get; set; } = string.Empty;

    /// <summary>Value associated with the event (e.g., sale amount, stock quantity)</summary>
    [Range(0, double.MaxValue)]
    public decimal? Value { get; set; }

    /// <summary>Reference to related entity (SaleId, InventoryItemId, etc.)</summary>
    public int? EntityId { get; set; }

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    /// <summary>User who triggered the event</summary>
    public string? UserId { get; set; }

    public DateTime EventDateTime { get; set; } = DateTime.UtcNow;

    /// <summary>For performance grouping (Hour, Day, etc.)</summary>
    public DateTime EventDateHour { get; set; } = DateTime.UtcNow;
}
```

### Step 1.2: Create OperationalService

**File:** `Services/IOperationalService.cs`

```csharp
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Services;

public interface IOperationalService
{
    Task LogEventAsync(string eventType, int businessId, decimal? value = null, int? entityId = null, string? description = null, string? userId = null);

    Task<OperationalDashboardData> GetDashboardDataAsync(int businessId, DateTime? fromDate = null);

    Task<List<OperationalMetric>> GetHourlyMetricsAsync(int businessId, int hoursBack = 24);

    Task<decimal> GetAverageTransactionValueAsync(int businessId, DateTime startDate, DateTime endDate);

    Task<int> GetTransactionCountAsync(int businessId, DateTime startDate, DateTime endDate);

    Task<List<OperationalEvent>> GetRecentEventsAsync(int businessId, int count = 20);
}

public class OperationalDashboardData
{
    public decimal TodaySales { get; set; }
    public int TodayTransactions { get; set; }
    public decimal AverageTransactionValue { get; set; }
    public int LowStockItems { get; set; }
    public decimal MostRecentHourSales { get; set; }
    public int PeakHourOfDay { get; set; }
}

public class OperationalMetric
{
    public DateTime HourStartTime { get; set; }
    public decimal HourSales { get; set; }
    public int HourTransactions { get; set; }
}

public class OperationalEvent
{
    public int OperationalLogId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public decimal? Value { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public DateTime EventDateTime { get; set; }
}
```

**File:** `Services/OperationalService.cs`

```csharp
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Services;

public class OperationalService : IOperationalService
{
    private readonly ApplicationDbContext _context;

    public OperationalService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task LogEventAsync(string eventType, int businessId, decimal? value = null, int? entityId = null, string? description = null, string? userId = null)
    {
        var now = DateTime.UtcNow;
        var log = new OperationalLog
        {
            EventType = eventType,
            BusinessId = businessId,
            Value = value,
            EntityId = entityId,
            Description = description ?? string.Empty,
            UserId = userId,
            EventDateTime = now,
            EventDateHour = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0, DateTimeKind.Utc)
        };

        _context.OperationalLogs.Add(log);
        await _context.SaveChangesAsync();
    }

    public async Task<OperationalDashboardData> GetDashboardDataAsync(int businessId, DateTime? fromDate = null)
    {
        var today = DateTime.UtcNow.Date;
        var fromDateTime = fromDate ?? today;

        var salesData = await _context.Sales
            .Where(s => s.BusinessId == businessId && s.Status != "Voided" && s.SaleDate >= fromDateTime)
            .ToListAsync();

        var todaySales = salesData.Where(s => s.SaleDate >= today && s.SaleDate < today.AddDays(1))
            .Sum(s => s.TotalAmount);

        var lowStockItems = await _context.InventoryItems
            .Where(ii => ii.BusinessId == businessId && ii.CurrentStock <= ii.ReorderLevel)
            .CountAsync();

        var avgTxnValue = salesData.Count > 0 ? salesData.Sum(s => s.TotalAmount) / salesData.Count : 0;

        // Get most recent hour sales
        var now = DateTime.UtcNow;
        var currentHourStart = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0, DateTimeKind.Utc);
        var mostRecentHourSales = salesData
            .Where(s => s.SaleDate >= currentHourStart)
            .Sum(s => s.TotalAmount);

        // Get peak hour (assuming data exists)
        var peakHour = 12; // Default
        var hourlyData = salesData
            .GroupBy(s => s.SaleDate.Hour)
            .OrderByDescending(g => g.Sum(s => s.TotalAmount))
            .FirstOrDefault();
        if (hourlyData != null)
            peakHour = hourlyData.Key;

        return new OperationalDashboardData
        {
            TodaySales = todaySales,
            TodayTransactions = salesData.Where(s => s.SaleDate >= today && s.SaleDate < today.AddDays(1)).Count(),
            AverageTransactionValue = avgTxnValue,
            LowStockItems = lowStockItems,
            MostRecentHourSales = mostRecentHourSales,
            PeakHourOfDay = peakHour
        };
    }

    public async Task<List<OperationalMetric>> GetHourlyMetricsAsync(int businessId, int hoursBack = 24)
    {
        var cutoffTime = DateTime.UtcNow.AddHours(-hoursBack);

        var sales = await _context.Sales
            .Where(s => s.BusinessId == businessId && s.Status != "Voided" && s.SaleDate >= cutoffTime)
            .ToListAsync();

        var metrics = sales
            .GroupBy(s => new DateTime(s.SaleDate.Year, s.SaleDate.Month, s.SaleDate.Day, s.SaleDate.Hour, 0, 0, DateTimeKind.Utc))
            .Select(g => new OperationalMetric
            {
                HourStartTime = g.Key,
                HourSales = g.Sum(s => s.TotalAmount),
                HourTransactions = g.Count()
            })
            .OrderBy(m => m.HourStartTime)
            .ToList();

        return metrics;
    }

    public async Task<decimal> GetAverageTransactionValueAsync(int businessId, DateTime startDate, DateTime endDate)
    {
        var sales = await _context.Sales
            .Where(s => s.BusinessId == businessId && s.Status != "Voided" && 
                   s.SaleDate >= startDate && s.SaleDate <= endDate)
            .ToListAsync();

        return sales.Count > 0 ? sales.Sum(s => s.TotalAmount) / sales.Count : 0;
    }

    public async Task<int> GetTransactionCountAsync(int businessId, DateTime startDate, DateTime endDate)
    {
        return await _context.Sales
            .CountAsync(s => s.BusinessId == businessId && s.Status != "Voided" && 
                            s.SaleDate >= startDate && s.SaleDate <= endDate);
    }

    public async Task<List<OperationalEvent>> GetRecentEventsAsync(int businessId, int count = 20)
    {
        var events = await _context.OperationalLogs
            .Where(ol => ol.BusinessId == businessId)
            .OrderByDescending(ol => ol.EventDateTime)
            .Take(count)
            .Join(_context.Users, ol => ol.UserId, u => u.Id, (ol, u) => new OperationalEvent
            {
                OperationalLogId = ol.OperationalLogId,
                EventType = ol.EventType,
                Value = ol.Value,
                Description = ol.Description,
                UserName = u.DisplayName,
                EventDateTime = ol.EventDateTime
            })
            .ToListAsync();

        return events;
    }
}
```

### Step 1.3: Register Service in Program.cs

Add to `Program.cs` in the services section:

```csharp
builder.Services.AddScoped<IOperationalService, OperationalService>();
```

### Step 1.4: Add DbSet to ApplicationDbContext

In `Data/ApplicationDbContext.cs`, add:

```csharp
public DbSet<OperationalLog> OperationalLogs => Set<OperationalLog>();
```

And in `OnModelCreating()`:

```csharp
builder.Entity<OperationalLog>(e =>
{
    e.ToTable("OperationalLogs");
    e.HasKey(x => x.OperationalLogId);
    e.Property(x => x.EventType).HasMaxLength(50).IsRequired();
    e.Property(x => x.Description).HasMaxLength(500);
    e.Property(x => x.EventDateTime).HasColumnType("datetime2(0)");
    e.Property(x => x.EventDateHour).HasColumnType("datetime2(0)");
    e.HasIndex(x => new { x.BusinessId, x.EventDateTime }).IsUnique(false);
    e.HasOne(x => x.Business)
        .WithMany()
        .HasForeignKey(x => x.BusinessId)
        .OnDelete(DeleteBehavior.Restrict);
});
```

### Step 1.5: Create OperationalDashboard Razor Page

**File:** `Pages/Reports/OperationalDashboard.cshtml.cs`

```csharp
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CoffeeXP_MIS.Pages.Reports;

[Authorize(Roles = "Manager,Admin,SuperAdmin")]
public class OperationalDashboardModel : PageModel
{
    private readonly IOperationalService _operationalService;
    private readonly ApplicationDbContext _context;

    public OperationalDashboardModel(IOperationalService operationalService, ApplicationDbContext context)
    {
        _operationalService = operationalService;
        _context = context;
    }

    public OperationalDashboardData DashboardData { get; set; } = new();
    public List<OperationalMetric> HourlyMetrics { get; set; } = new();
    public List<OperationalEvent> RecentEvents { get; set; } = new();

    public async Task OnGetAsync()
    {
        var businessId = _context.CurrentBusinessId ?? 0;
        if (businessId == 0) return;

        DashboardData = await _operationalService.GetDashboardDataAsync(businessId);
        HourlyMetrics = await _operationalService.GetHourlyMetricsAsync(businessId, 24);
        RecentEvents = await _operationalService.GetRecentEventsAsync(businessId, 15);
    }
}
```

**File:** `Pages/Reports/OperationalDashboard.cshtml`

```html
@page
@model OperationalDashboardModel

<div class="container-fluid my-4">
    <h1 class="mb-4">Operational Dashboard</h1>

    <!-- KPI Cards -->
    <div class="row mb-4">
        <div class="col-md-3">
            <div class="card border-primary">
                <div class="card-body text-center">
                    <h6 class="card-title text-muted">Today's Sales</h6>
                    <h3 class="text-primary">?@Model.DashboardData.TodaySales.ToString("N2")</h3>
                </div>
            </div>
        </div>
        <div class="col-md-3">
            <div class="card border-success">
                <div class="card-body text-center">
                    <h6 class="card-title text-muted">Transactions</h6>
                    <h3 class="text-success">@Model.DashboardData.TodayTransactions</h3>
                </div>
            </div>
        </div>
        <div class="col-md-3">
            <div class="card border-info">
                <div class="card-body text-center">
                    <h6 class="card-title text-muted">Avg Transaction</h6>
                    <h3 class="text-info">?@Model.DashboardData.AverageTransactionValue.ToString("N2")</h3>
                </div>
            </div>
        </div>
        <div class="col-md-3">
            <div class="card border-warning">
                <div class="card-body text-center">
                    <h6 class="card-title text-muted">Low Stock Items</h6>
                    <h3 class="text-warning">@Model.DashboardData.LowStockItems</h3>
                </div>
            </div>
        </div>
    </div>

    <div class="row mb-4">
        <div class="col-md-6">
            <div class="card">
                <div class="card-header">
                    <h6>Hourly Sales (24 hours)</h6>
                </div>
                <div class="card-body">
                    <canvas id="hourlyChart"></canvas>
                </div>
            </div>
        </div>

        <div class="col-md-6">
            <div class="card">
                <div class="card-header">
                    <h6>Recent Operational Events</h6>
                </div>
                <div class="card-body" style="max-height: 400px; overflow-y: auto;">
                    @foreach (var evt in Model.RecentEvents.Take(10))
                    {
                        <div class="small mb-2">
                            <strong>@evt.EventType</strong> - @evt.UserName<br />
                            <span class="text-muted">@evt.EventDateTime.ToString("HH:mm:ss")</span>
                            @if (evt.Value.HasValue)
                            {
                                <span>?@evt.Value.Value.ToString("N2")</span>
                            }
                        </div>
                        <hr />
                    }
                </div>
            </div>
        </div>
    </div>
</div>

@section Scripts {
    <script src="https://cdn.jsdelivr.net/npm/chart.js"></script>
    <script>
        // Hourly chart
        const ctx = document.getElementById('hourlyChart').getContext('2d');
        const hourlyData = @Html.Raw(System.Text.Json.JsonSerializer.Serialize(Model.HourlyMetrics));

        new Chart(ctx, {
            type: 'bar',
            data: {
                labels: hourlyData.map(m => new Date(m.hourStartTime).toLocaleTimeString([], {hour: '2-digit', minute:'2-digit'})),
                datasets: [{
                    label: 'Sales (?)',
                    data: hourlyData.map(m => m.hourSales),
                    backgroundColor: '#007bff'
                }]
            },
            options: {
                responsive: true,
                scales: {
                    y: { beginAtZero: true }
                }
            }
        });
    </script>
}
```

---

## PHASE 2: ENHANCED BUDGET MONITORING
**Objective:** Add budget-by-expense-category tracking and variance analysis

### Step 2.1: Add BudgetLineItem Model

**File:** `Models/BudgetLineItem.cs`

```csharp
using System.ComponentModel.DataAnnotations;

namespace CoffeeXP_MIS.Models;

/// <summary>
/// Budget allocation for a specific expense category within a budget.
/// Allows breaking down a budget by expense type (Rent, Supplies, Wages, etc.)
/// </summary>
public sealed class BudgetLineItem
{
    public int BudgetLineItemId { get; set; }

    public int BudgetId { get; set; }
    public Budget? Budget { get; set; }

    public int? ExpenseCategoryId { get; set; }
    public ExpenseCategory? ExpenseCategory { get; set; }

    [MaxLength(100)]
    public string? LineItemDescription { get; set; }

    [Range(0, double.MaxValue)]
    public decimal ProjectedAmount { get; set; }

    /// <summary>Actual amount spent in this category during the budget period (auto-updated)</summary>
    [Range(0, double.MaxValue)]
    public decimal ActualAmount { get; set; }

    /// <summary>Percentage variance: ((Actual - Projected) / Projected) * 100. Negative = under budget.</summary>
    public decimal VariancePercent { get; set; }
}
```

### Step 2.2: Update Budget Model

Edit `Models/Budget.cs` to add:

```csharp
public ICollection<BudgetLineItem> LineItems { get; set; } = new List<BudgetLineItem>();
```

### Step 2.3: Add BudgetLineItem to ApplicationDbContext

In `Data/ApplicationDbContext.cs`:

```csharp
public DbSet<BudgetLineItem> BudgetLineItems => Set<BudgetLineItem>();
```

And in `OnModelCreating()`:

```csharp
builder.Entity<BudgetLineItem>(e =>
{
    e.ToTable("BudgetLineItems");
    e.HasKey(x => x.BudgetLineItemId);
    e.Property(x => x.ProjectedAmount).HasColumnType("decimal(18,2)");
    e.Property(x => x.ActualAmount).HasColumnType("decimal(18,2)");
    e.Property(x => x.VariancePercent).HasColumnType("decimal(5,2)");
    e.Property(x => x.LineItemDescription).HasMaxLength(100);
    e.HasOne(x => x.Budget)
        .WithMany(x => x.LineItems)
        .HasForeignKey(x => x.BudgetId)
        .OnDelete(DeleteBehavior.Cascade);
    e.HasOne(x => x.ExpenseCategory)
        .WithMany()
        .HasForeignKey(x => x.ExpenseCategoryId)
        .IsRequired(false)
        .OnDelete(DeleteBehavior.SetNull);
});
```

### Step 2.4: Create Enhanced Budget Monitoring Dashboard

**File:** `Pages/Reports/BudgetMonitoring.cshtml.cs`

```csharp
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Reports;

[Authorize(Roles = "Accountant,Manager,Admin,SuperAdmin")]
public class BudgetMonitoringModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public BudgetMonitoringModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public Budget? CurrentBudget { get; set; }
    public List<BudgetLineItemView> LineItemsView { get; set; } = new();
    public decimal TotalVariancePercent { get; set; }
    public string BudgetStatus { get; set; } = "On Track";

    public class BudgetLineItemView
    {
        public string CategoryName { get; set; } = string.Empty;
        public decimal ProjectedAmount { get; set; }
        public decimal ActualAmount { get; set; }
        public decimal VariancePercent { get; set; }
        public string VarianceStatus { get; set; } = "Good"; // Good, Warning, Critical
    }

    public async Task OnGetAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        CurrentBudget = await _context.Budgets
            .Where(b => b.StartDate <= today && b.EndDate >= today)
            .FirstOrDefaultAsync();

        if (CurrentBudget == null)
            return;

        // Calculate actual amounts from expenses grouped by category
        var expenses = await _context.Expenses
            .Where(e => e.BusinessId == CurrentBudget.BusinessId &&
                       e.ExpenseDate >= CurrentBudget.StartDate.ToDateTime(new TimeOnly(0, 0)) &&
                       e.ExpenseDate <= CurrentBudget.EndDate.ToDateTime(new TimeOnly(23, 59, 59)) &&
                       e.DeletedAt == null)
            .GroupBy(e => e.ExpenseCategoryId)
            .Select(g => new { CategoryId = g.Key, Total = g.Sum(e => e.Amount) })
            .ToListAsync();

        var lineItems = await _context.BudgetLineItems
            .Where(bli => bli.BudgetId == CurrentBudget.BudgetId)
            .Include(bli => bli.ExpenseCategory)
            .ToListAsync();

        LineItemsView = lineItems.Select(li =>
        {
            var actual = expenses.FirstOrDefault(e => e.CategoryId == li.ExpenseCategoryId)?.Total ?? 0;
            var variance = li.ProjectedAmount > 0
                ? ((actual - li.ProjectedAmount) / li.ProjectedAmount) * 100
                : 0;

            var status = "Good";
            if (variance > 10) status = "Warning";
            if (variance > 20) status = "Critical";

            return new BudgetLineItemView
            {
                CategoryName = li.ExpenseCategory?.ExpenseCategoryName ?? "Unassigned",
                ProjectedAmount = li.ProjectedAmount,
                ActualAmount = actual,
                VariancePercent = (decimal)variance,
                VarianceStatus = status
            };
        }).ToList();

        TotalVariancePercent = LineItemsView.Count > 0 
            ? LineItemsView.Average(x => (double)x.VariancePercent)
            : 0;

        BudgetStatus = TotalVariancePercent > 10 ? "At Risk" : "On Track";
    }
}
```

**File:** `Pages/Reports/BudgetMonitoring.cshtml`

```html
@page
@model BudgetMonitoringModel

<div class="container-fluid my-4">
    <h1 class="mb-4">Budget Monitoring</h1>

    @if (Model.CurrentBudget == null)
    {
        <div class="alert alert-info">
            No active budget for the current period. Create a budget to enable monitoring.
        </div>
    }
    else
    {
        <!-- Budget Summary -->
        <div class="row mb-4">
            <div class="col-md-4">
                <div class="card">
                    <div class="card-body">
                        <h6 class="card-title">Period</h6>
                        <p>@Model.CurrentBudget.StartDate.ToShortDateString() - @Model.CurrentBudget.EndDate.ToShortDateString()</p>
                    </div>
                </div>
            </div>
            <div class="col-md-4">
                <div class="card">
                    <div class="card-body">
                        <h6 class="card-title">Total Variance</h6>
                        <h4 class="@(Model.BudgetStatus == "On Track" ? "text-success" : "text-warning")">
                            @Model.TotalVariancePercent.ToString("F1")%
                        </h4>
                        <small>@Model.BudgetStatus</small>
                    </div>
                </div>
            </div>
        </div>

        <!-- Budget Line Items Table -->
        <div class="card">
            <div class="card-header">
                <h6>Expense Category Breakdown</h6>
            </div>
            <div class="table-responsive">
                <table class="table table-hover">
                    <thead>
                        <tr>
                            <th>Category</th>
                            <th class="text-end">Projected</th>
                            <th class="text-end">Actual</th>
                            <th class="text-end">Variance %</th>
                            <th>Status</th>
                        </tr>
                    </thead>
                    <tbody>
                        @foreach (var item in Model.LineItemsView)
                        {
                            <tr>
                                <td>@item.CategoryName</td>
                                <td class="text-end">?@item.ProjectedAmount.ToString("N2")</td>
                                <td class="text-end">?@item.ActualAmount.ToString("N2")</td>
                                <td class="text-end">
                                    <span class="badge @(item.VarianceStatus == "Critical" ? "bg-danger" : item.VarianceStatus == "Warning" ? "bg-warning" : "bg-success")">
                                        @item.VariancePercent.ToString("F1")%
                                    </span>
                                </td>
                                <td>
                                    @item.VarianceStatus
                                </td>
                            </tr>
                        }
                    </tbody>
                </table>
            </div>
        </div>
    }
</div>
```

---

## PHASE 3: PERFORMANCE MONITORING
**Objective:** Add performance targets and alert system

### Step 3.1: Add PerformanceTarget Model

**File:** `Models/PerformanceTarget.cs`

```csharp
using System.ComponentModel.DataAnnotations;

namespace CoffeeXP_MIS.Models;

/// <summary>
/// Individual or departmental performance targets/goals for tracking.
/// Example: Barista should sell ?5000/day, or achieve 50 transactions/day
/// </summary>
public sealed class PerformanceTarget
{
    public int PerformanceTargetId { get; set; }
    public int BusinessId { get; set; }
    public Business? Business { get; set; }

    /// <summary>User being targeted (for individual targets)</summary>
    public string? UserId { get; set; }

    /// <summary>Target type: Sales, Transactions, AverageOrderValue, Inventory, etc.</summary>
    [Required, MaxLength(50)]
    public string TargetType { get; set; } = string.Empty;

    /// <summary>Target value (e.g., 5000 for ?5000 sales)</summary>
    [Range(0, double.MaxValue)]
    public decimal TargetValue { get; set; }

    /// <summary>Period: Daily, Weekly, Monthly</summary>
    [Required, MaxLength(20)]
    public string PeriodType { get; set; } = "Daily";

    /// <summary>Active or Inactive</summary>
    [Required, MaxLength(20)]
    public string Status { get; set; } = "Active";

    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
```

### Step 3.2: Add PerformanceAlert Model

**File:** `Models/PerformanceAlert.cs`

```csharp
using System.ComponentModel.DataAnnotations;

namespace CoffeeXP_MIS.Models;

/// <summary>
/// Alert generated when performance falls below target or threshold exceeded
/// </summary>
public sealed class PerformanceAlert
{
    public int PerformanceAlertId { get; set; }
    public int BusinessId { get; set; }
    public Business? Business { get; set; }

    public int PerformanceTargetId { get; set; }
    public PerformanceTarget? PerformanceTarget { get; set; }

    /// <summary>User the alert relates to</summary>
    public string? UserId { get; set; }

    /// <summary>BelowTarget, CriticallyBelowTarget, AchievedTarget</summary>
    [Required, MaxLength(50)]
    public string AlertType { get; set; } = string.Empty;

    /// <summary>Current actual performance value</summary>
    public decimal ActualValue { get; set; }

    /// <summary>Target value at time of alert</summary>
    public decimal TargetValue { get; set; }

    /// <summary>Performance percentage: (Actual / Target) * 100</summary>
    public decimal PerformancePercent { get; set; }

    /// <summary>Active, Acknowledged, Resolved</summary>
    [Required, MaxLength(20)]
    public string Status { get; set; } = "Active";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? AcknowledgedAt { get; set; }
    public string? AcknowledgedByUserId { get; set; }

    [MaxLength(500)]
    public string? Resolution { get; set; }
}
```

### Step 3.3: Register Models in ApplicationDbContext

In `Data/ApplicationDbContext.cs`:

```csharp
public DbSet<PerformanceTarget> PerformanceTargets => Set<PerformanceTarget>();
public DbSet<PerformanceAlert> PerformanceAlerts => Set<PerformanceAlert>();
```

And in `OnModelCreating()`:

```csharp
builder.Entity<PerformanceTarget>(e =>
{
    e.ToTable("PerformanceTargets");
    e.HasKey(x => x.PerformanceTargetId);
    e.Property(x => x.TargetType).HasMaxLength(50).IsRequired();
    e.Property(x => x.PeriodType).HasMaxLength(20).IsRequired();
    e.Property(x => x.Status).HasMaxLength(20);
    e.Property(x => x.TargetValue).HasColumnType("decimal(18,2)");
    e.Property(x => x.StartDate).HasColumnType("datetime2(0)");
    e.Property(x => x.EndDate).HasColumnType("datetime2(0)");
    e.Property(x => x.CreatedAt).HasColumnType("datetime2(0)");
    e.HasOne(x => x.Business)
        .WithMany()
        .HasForeignKey(x => x.BusinessId)
        .OnDelete(DeleteBehavior.Restrict);
});

builder.Entity<PerformanceAlert>(e =>
{
    e.ToTable("PerformanceAlerts");
    e.HasKey(x => x.PerformanceAlertId);
    e.Property(x => x.AlertType).HasMaxLength(50).IsRequired();
    e.Property(x => x.ActualValue).HasColumnType("decimal(18,2)");
    e.Property(x => x.TargetValue).HasColumnType("decimal(18,2)");
    e.Property(x => x.PerformancePercent).HasColumnType("decimal(5,2)");
    e.Property(x => x.Status).HasMaxLength(20);
    e.Property(x => x.Resolution).HasMaxLength(500);
    e.Property(x => x.CreatedAt).HasColumnType("datetime2(0)");
    e.Property(x => x.AcknowledgedAt).HasColumnType("datetime2(0)");
    e.HasOne(x => x.Business)
        .WithMany()
        .HasForeignKey(x => x.BusinessId)
        .OnDelete(DeleteBehavior.Restrict);
    e.HasOne(x => x.PerformanceTarget)
        .WithMany()
        .HasForeignKey(x => x.PerformanceTargetId)
        .OnDelete(DeleteBehavior.Cascade);
});
```

### Step 3.4: Create Performance Monitoring Service

**File:** `Services/IPerformanceMonitoringService.cs`

```csharp
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Services;

public interface IPerformanceMonitoringService
{
    Task<decimal> GetActualPerformanceAsync(int businessId, string userId, string targetType, string periodType, DateTime periodStart, DateTime periodEnd);

    Task GenerateAlertsAsync(int businessId);

    Task<List<PerformanceAlert>> GetActiveAlertsAsync(int businessId, string? userId = null);

    Task AcknowledgeAlertAsync(int alertId, string acknowledgedByUserId);

    Task<List<PerformanceTargetPerformance>> GetPerformanceSummaryAsync(int businessId);
}

public class PerformanceTargetPerformance
{
    public string? UserName { get; set; }
    public string TargetType { get; set; } = string.Empty;
    public decimal TargetValue { get; set; }
    public decimal ActualValue { get; set; }
    public decimal PerformancePercent { get; set; }
    public string Status { get; set; } = string.Empty;
}
```

---

## SUMMARY

This roadmap provides:

1. **Phase 1** - Operational dashboards with real-time KPI tracking
2. **Phase 2** - Enhanced budget monitoring with expense category breakdown
3. **Phase 3** - Performance monitoring with targets and alerts
4. **Phase 4** - Departmental reports (requires Department field addition)
5. **Phase 5** - Trend analysis and executive summaries

Each phase includes:
- New Models
- New Services
- Database context updates
- Razor page examples

You can implement these phases incrementally and build out your system module by module.

