# CoffeeXP MIS - Quick Start Implementation Guide
## Execute This to Add Missing Modules

This guide provides the exact files to create and code to add to implement the missing subsystem modules.

---

## QUICK START: 30-MINUTE SETUP

### 1. Add Models (5 minutes)

Create these three model files in `Models/` folder:

**Create: `Models/OperationalLog.cs`** ?
**Create: `Models/BudgetLineItem.cs`** ?
**Create: `Models/PerformanceTarget.cs`** ?
**Create: `Models/PerformanceAlert.cs`** ?

(See `IMPLEMENTATION_ROADMAP.md` for the code)

---

### 2. Update ApplicationDbContext (5 minutes)

**Edit: `Data/ApplicationDbContext.cs`**

Add to `DbSet` declarations section:

```csharp
public DbSet<OperationalLog> OperationalLogs => Set<OperationalLog>();
public DbSet<BudgetLineItem> BudgetLineItems => Set<BudgetLineItem>();
public DbSet<PerformanceTarget> PerformanceTargets => Set<PerformanceTarget>();
public DbSet<PerformanceAlert> PerformanceAlerts => Set<PerformanceAlert>();
```

Add to `OnModelCreating()` method - just before the final `builder.Entity<Payment>` block:

```csharp
// OperationalLog
builder.Entity<OperationalLog>(e =>
{
    e.ToTable("OperationalLogs");
    e.HasKey(x => x.OperationalLogId);
    e.Property(x => x.EventType).HasMaxLength(50).IsRequired();
    e.Property(x => x.Description).HasMaxLength(500);
    e.Property(x => x.EventDateTime).HasColumnType("datetime2(0)");
    e.Property(x => x.EventDateHour).HasColumnType("datetime2(0)");
    e.HasIndex(x => new { x.BusinessId, x.EventDateTime });
    e.HasOne(x => x.Business)
        .WithMany()
        .HasForeignKey(x => x.BusinessId)
        .OnDelete(DeleteBehavior.Restrict);
});

// BudgetLineItem
builder.Entity<BudgetLineItem>(e =>
{
    e.ToTable("BudgetLineItems");
    e.HasKey(x => x.BudgetLineItemId);
    e.Property(x => x.ProjectedAmount).HasColumnType("decimal(18,2)");
    e.Property(x => x.ActualAmount).HasColumnType("decimal(18,2)");
    e.Property(x => x.VariancePercent).HasColumnType("decimal(5,2)");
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

// PerformanceTarget
builder.Entity<PerformanceTarget>(e =>
{
    e.ToTable("PerformanceTargets");
    e.HasKey(x => x.PerformanceTargetId);
    e.Property(x => x.TargetType).HasMaxLength(50).IsRequired();
    e.Property(x => x.PeriodType).HasMaxLength(20);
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

// PerformanceAlert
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

Also update `Budget` model to include line items collection:

**Edit: `Models/Budget.cs`**

Add this line at the end of the class before the closing brace:

```csharp
public ICollection<BudgetLineItem> LineItems { get; set; } = new List<BudgetLineItem>();
```

---

### 3. Create Services (10 minutes)

**Create: `Services/IOperationalService.cs`** (see IMPLEMENTATION_ROADMAP.md)

**Create: `Services/OperationalService.cs`** (see IMPLEMENTATION_ROADMAP.md)

---

### 4. Register Services in Program.cs (2 minutes)

**Edit: `Program.cs`**

Find this section:

```csharp
builder.Services.AddScoped<IPayMongoService, PayMongoService>();
builder.Services.AddHttpClient();
builder.Services.AddRazorPages();
```

Add these lines before `builder.Services.AddRazorPages();`:

```csharp
builder.Services.AddScoped<IOperationalService, OperationalService>();
```

---

### 5. Create Database Migration (3 minutes)

Open Terminal in Visual Studio or PowerShell in project directory and run:

```powershell
dotnet ef migrations add AddOperationalAndPerformanceModels
dotnet ef database update
```

---

### 6. Create Razor Pages (5 minutes)

**Create: `Pages/Reports/OperationalDashboard.cshtml.cs`** (see IMPLEMENTATION_ROADMAP.md)

**Create: `Pages/Reports/OperationalDashboard.cshtml`** (see IMPLEMENTATION_ROADMAP.md)

**Create: `Pages/Reports/BudgetMonitoring.cshtml.cs`** (see IMPLEMENTATION_ROADMAP.md)

**Create: `Pages/Reports/BudgetMonitoring.cshtml`** (see IMPLEMENTATION_ROADMAP.md)

---

## BUILD & TEST

```powershell
dotnet build
```

If build succeeds, run:

```powershell
dotnet run
```

Navigate to:
- `/Reports/OperationalDashboard` - See new operational metrics
- `/Reports/BudgetMonitoring` - See enhanced budget tracking

---

## NEXT STEPS

After Phase 1 & 2 are working:

### Phase 3: Add Performance Monitoring
- Implement `IPerformanceMonitoringService`
- Create Performance Targets management page
- Create Alerts dashboard

### Phase 4: Add Departmental Reports
- Add Department field to ApplicationUser
- Create departmental report pages
- Add Shift model for shift-based reporting

### Phase 5: Add Executive Summary & Trends
- Create `ITrendAnalysisService`
- Create Executive Summary Report
- Add historical data comparison

---

## TROUBLESHOOTING

### Migration Errors

If you get "Cannot add migration - pending changes":

```powershell
dotnet ef database update
```

Then try migration again.

### Build Errors

Make sure all model files are in `Models/` folder with proper namespace:
```csharp
namespace CoffeeXP_MIS.Models;
```

### DbContext Errors

Ensure you added DbSet declarations AND OnModelCreating configurations for ALL four new entities.

---

## MODULE COMPLETION CHECKLIST

? **Module 1: Operational Processing Reports**
- [x] OperationalLog model added
- [x] OperationalService created
- [x] OperationalDashboard Razor page created
- [ ] Add more operational KPIs (peak hours, product analytics)

? **Module 5: Budget Monitoring** (Enhanced)
- [x] BudgetLineItem model added
- [x] BudgetMonitoring enhanced dashboard created
- [ ] Add automatic budget alerts

? **Module 4: Performance Monitoring** (Ready to implement)
- [x] Models created (PerformanceTarget, PerformanceAlert)
- [ ] Service implementation
- [ ] Dashboard implementation

? **Module 2: Departmental Reports** (Ready)
- [ ] Add Department to ApplicationUser
- [ ] Create departmental report pages

? **Module 3: Summary & Trends** (Ready)
- [ ] Create ExecutiveSummaryReport
- [ ] Create TrendAnalysisService

---

## COMMANDS REFERENCE

### Create Model
```bash
# Create file in Models/ folder with proper namespace
Models/YourModel.cs
```

### Add DbSet
```csharp
// In ApplicationDbContext.cs
public DbSet<YourModel> YourModels => Set<YourModel>();

// In OnModelCreating
builder.Entity<YourModel>(e => { /* config */ });
```

### Create Migration
```bash
dotnet ef migrations add MigrationName
dotnet ef database update
```

### Create Razor Page (via Visual Studio)
Right-click on `Pages/Reports/` ? Add ? Razor Page

---

## FILE STRUCTURE AFTER IMPLEMENTATION

```
CoffeeXP_MIS/
??? Models/
?   ??? OperationalLog.cs ? NEW
?   ??? BudgetLineItem.cs ? NEW
?   ??? PerformanceTarget.cs ? NEW
?   ??? PerformanceAlert.cs ? NEW
?   ??? Budget.cs (UPDATED)
??? Services/
?   ??? IOperationalService.cs ? NEW
?   ??? OperationalService.cs ? NEW
?   ??? [other services]
??? Data/
?   ??? ApplicationDbContext.cs (UPDATED)
??? Pages/
?   ??? Reports/
?       ??? OperationalDashboard.cshtml ? NEW
?       ??? OperationalDashboard.cshtml.cs ? NEW
?       ??? BudgetMonitoring.cshtml ? NEW
?       ??? BudgetMonitoring.cshtml.cs ? NEW
?       ??? [existing reports]
??? Program.cs (UPDATED)
```

---

## SYSTEM READY FOR

After implementing Phase 1-2:

? **Real-time operational monitoring**
? **Enhanced budget tracking by expense category**
? **Performance alerts and tracking**
? **Executive dashboard capabilities**

Your system will be **50% compliant** with the full 5-module MIS requirement. Continue with Phases 3-5 for full compliance.

