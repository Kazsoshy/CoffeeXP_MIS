using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Multi-tenant: tenant is set in TenantResolutionMiddleware (before any handler runs). This registration must be last so all code gets the tenant-aware context.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantProvider, TenantProvider>();
builder.Services.AddScoped<ApplicationDbContext>(sp =>
{
    var options = sp.GetRequiredService<DbContextOptions<ApplicationDbContext>>();
    var tenant = sp.GetRequiredService<ITenantProvider>();
    var httpContext = sp.GetService<Microsoft.AspNetCore.Http.IHttpContextAccessor>();
    return new ApplicationDbContext(options, tenant, httpContext);
});

builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddScoped<Microsoft.AspNetCore.Identity.IUserClaimsPrincipalFactory<ApplicationUser>, ApplicationUserClaimsPrincipalFactory>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IArchiveService, ArchiveService>();
builder.Services.AddScoped<IArchiveJobService, ArchiveJobService>();
builder.Services.AddScoped<ISubscriptionService, SubscriptionService>();
builder.Services.AddScoped<IPayMongoService, PayMongoService>();
builder.Services.AddHttpClient();
builder.Services.AddRazorPages();

var app = builder.Build();

// Seed roles, default businesses, plans, and trials (all environments). Seed default SuperAdmin user only in Development.
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    await EnsureDefaultBusinessesExistAsync(services);
    await SeedPlansAsync(services);
    await EnsureDefaultBusinessesHaveTrialAsync(services);
    await SeedIdentityDataAsync(services, app.Environment);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<CoffeeXP_MIS.Services.TenantResolutionMiddleware>();
app.UseMiddleware<CoffeeXP_MIS.Services.RequireBusinessMiddleware>();
app.UseMiddleware<CoffeeXP_MIS.Services.SubscriptionCheckMiddleware>();

app.MapRazorPages();

// Chart/data APIs (JSON for Chart.js, DataTables)
app.MapGet("/api/charts/sales-by-day", async (ApplicationDbContext db, int? days) =>
{
    var d = days ?? 14;
    var start = DateTime.UtcNow.Date.AddDays(-d);
    var list = await db.Sales
        .Where(s => s.SaleDate >= start)
        .GroupBy(s => new { s.SaleDate.Year, s.SaleDate.Month, s.SaleDate.Day })
        .Select(g => new { date = g.Key.Year + "-" + g.Key.Month.ToString("D2") + "-" + g.Key.Day.ToString("D2"), total = g.Sum(s => s.TotalAmount) })
        .OrderBy(x => x.date)
        .ToListAsync();
    return Results.Ok(list);
}).RequireAuthorization();

app.MapGet("/api/charts/sales-by-category", async (ApplicationDbContext db, DateTime? start, DateTime? end) =>
{
    var startDate = start?.Date ?? DateTime.UtcNow.Date.AddMonths(-1);
    var endDate = (end?.Date ?? DateTime.UtcNow.Date).AddDays(1);
    var list = await db.SaleDetails
        .Where(sd => sd.Sale!.SaleDate >= startDate && sd.Sale.SaleDate < endDate)
        .GroupBy(sd => sd.Product!.Category!.CategoryName)
        .Select(g => new { label = g.Key ?? "Uncategorized", value = g.Sum(sd => sd.Subtotal) })
        .OrderByDescending(x => x.value)
        .ToListAsync();
    return Results.Ok(list);
}).RequireAuthorization();

app.MapGet("/api/charts/top-products", async (ApplicationDbContext db, int? limit, DateTime? start, DateTime? end) =>
{
    var startDate = start?.Date ?? DateTime.UtcNow.Date.AddMonths(-1);
    var endDate = (end?.Date ?? DateTime.UtcNow.Date).AddDays(1);
    var top = await db.SaleDetails
        .Where(sd => sd.Sale!.SaleDate >= startDate && sd.Sale.SaleDate < endDate)
        .GroupBy(sd => new { sd.ProductId, sd.Product!.ProductName })
        .Select(g => new { productName = g.Key.ProductName, quantity = g.Sum(sd => sd.Quantity), revenue = g.Sum(sd => sd.Subtotal) })
        .OrderByDescending(x => x.revenue)
        .Take(limit ?? 10)
        .ToListAsync();
    return Results.Ok(top);
}).RequireAuthorization();

// Line chart data by year and month
app.MapGet("/api/charts/sales-scatter-by-year", async (ApplicationDbContext db, int? year, int? month) =>
{
    var targetYear = year ?? DateTime.UtcNow.Year;
    var targetMonth = month ?? 0;
    
    DateTime start, end;
    
    if (targetMonth > 0 && targetMonth <= 12)
    {
        // Specific month
        start = new DateTime(targetYear, targetMonth, 1);
        end = start.AddMonths(1);
    }
    else
    {
        // Entire year
        start = new DateTime(targetYear, 1, 1);
        end = start.AddYears(1);
    }
    
    // Group by actual calendar date (YYYY-MM-DD), then aggregate sales for that day
    var salesByDate = await db.Sales
        .Where(s => s.SaleDate >= start && s.SaleDate < end && s.Status != "Voided")
        .GroupBy(s => s.SaleDate.Date)  // Group by full calendar date
        .Select(g => new { 
            date = g.Key,
            totalAmount = g.Sum(s => s.TotalAmount),
            transactionCount = g.Count()
        })
        .OrderBy(x => x.date)
        .ToListAsync();
    
    // Convert to chart format
    var list = salesByDate.Select(s => new { 
        x = targetMonth > 0 ? s.date.Day : s.date.DayOfYear,  // Day of month or day of year
        y = s.totalAmount,
        date = s.date.ToString("yyyy-MM-dd"),
        amount = s.totalAmount,
        transactions = s.transactionCount
    }).ToList();
    
    return Results.Ok(list);
}).RequireAuthorization();

// Actual sales vs projected budget per period (for managers/admins)
app.MapGet("/api/charts/budget-vs-actual", async (ApplicationDbContext db, int? limit) =>
{
    var take = Math.Min(limit ?? 12, 24);
    var budgets = await db.Budgets
        .OrderByDescending(b => b.EndDate)
        .Take(take)
        .Select(b => new { b.BudgetId, b.StartDate, b.EndDate, b.ProjectedSales })
        .ToListAsync();
    if (budgets.Count == 0)
        return Results.Ok(Array.Empty<object>());

    var minStart = budgets.Min(b => b.StartDate).ToDateTime(TimeOnly.MinValue);
    var maxEnd = budgets.Max(b => b.EndDate).AddDays(1).ToDateTime(TimeOnly.MinValue);
    var salesInRange = await db.Sales
        .Where(s => s.SaleDate >= minStart && s.SaleDate < maxEnd)
        .Select(s => new { s.SaleDate, s.TotalAmount })
        .ToListAsync();

    var result = new List<object>();
    foreach (var b in budgets.OrderBy(x => x.StartDate))
    {
        var startDt = b.StartDate.ToDateTime(TimeOnly.MinValue);
        var endDt = b.EndDate.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var actual = salesInRange
            .Where(s => s.SaleDate >= startDt && s.SaleDate < endDt)
            .Sum(s => s.TotalAmount);
        result.Add(new
        {
            periodLabel = b.StartDate.ToString("MMM d") + " – " + b.EndDate.ToString("MMM d, yyyy"),
            projectedSales = (decimal)b.ProjectedSales,
            actualSales = actual
        });
    }
    return Results.Ok(result);
}).RequireAuthorization();

// Revenue by year chart data
app.MapGet("/api/charts/revenue-by-year", async (ApplicationDbContext db, int? years) =>
{
    var yearsCount = years ?? 5;
    var now = DateTime.UtcNow;
    var startYear = now.Year - yearsCount + 1;
    
    var yearlyData = new List<object>();
    
    for (int year = startYear; year <= now.Year; year++)
    {
        var yearStart = new DateTime(year, 1, 1);
        var yearEnd = new DateTime(year + 1, 1, 1);
        
        var yearRevenue = await db.Sales
            .Where(s => s.Status != "Voided" && s.SaleDate >= yearStart && s.SaleDate < yearEnd)
            .SumAsync(s => s.TotalAmount);
        
        yearlyData.Add(new { year = year.ToString(), revenue = yearRevenue });
    }
    
    return Results.Ok(yearlyData);
}).RequireAuthorization();

// SaaS Subscription APIs
app.MapGet("/api/subscription/status", async (HttpContext ctx, ISubscriptionService subSvc, ITenantProvider tenant) =>
{
    var bid = tenant.CurrentBusinessId;
    if (!bid.HasValue) return Results.Json(new { active = false });
    var status = await subSvc.GetSubscriptionStatusAsync(bid.Value);
    return Results.Json(new { active = status?.IsActive ?? false, status = status?.Status });
}).RequireAuthorization();

app.MapPost("/api/paymongo/webhook", async (HttpContext ctx, IPayMongoService payMongo) =>
{
    using var reader = new StreamReader(ctx.Request.Body);
    var payload = await reader.ReadToEndAsync();
    var signature = ctx.Request.Headers["x-paymongo-signature"].FirstOrDefault() ?? "";
    var ok = await payMongo.HandleWebhookAsync(payload, signature);
    return ok ? Results.Ok() : Results.BadRequest();
});

app.Run();

/// <summary>Ensures BusinessId 1 and 2 exist so Admins assigned to them never hit FK errors. Runs on every app startup.</summary>
static async Task EnsureDefaultBusinessesExistAsync(IServiceProvider services)
{
    var db = services.GetRequiredService<CoffeeXP_MIS.Data.ApplicationDbContext>();
    await db.Database.ExecuteSqlRawAsync(
        "IF NOT EXISTS (SELECT 1 FROM Businesses WHERE BusinessId = 1) BEGIN SET IDENTITY_INSERT Businesses ON; INSERT INTO Businesses (BusinessId, BusinessName, SubscriptionStatus, Status, CreatedAt) VALUES (1, N'Default Business', N'Active', N'active', GETUTCDATE()); SET IDENTITY_INSERT Businesses OFF; END");
    await db.Database.ExecuteSqlRawAsync(
        "IF NOT EXISTS (SELECT 1 FROM Businesses WHERE BusinessId = 2) BEGIN SET IDENTITY_INSERT Businesses ON; INSERT INTO Businesses (BusinessId, BusinessName, SubscriptionStatus, Status, CreatedAt) VALUES (2, N'Coffee Shop Two', N'Active', N'active', GETUTCDATE()); SET IDENTITY_INSERT Businesses OFF; END");
}

static async Task EnsureDefaultBusinessesHaveTrialAsync(IServiceProvider services)
{
    var db = services.GetRequiredService<CoffeeXP_MIS.Data.ApplicationDbContext>();
    var subSvc = services.GetRequiredService<CoffeeXP_MIS.Services.ISubscriptionService>();
    foreach (var bid in new[] { 1, 2 })
    {
        var hasSub = await db.Subscriptions.AnyAsync(s => s.BusinessId == bid);
        if (!hasSub)
            await subSvc.CreateTrialSubscriptionAsync(bid);
    }
}

static async Task SeedPlansAsync(IServiceProvider services)
{
    var db = services.GetRequiredService<CoffeeXP_MIS.Data.ApplicationDbContext>();
    if (await db.Plans.AnyAsync()) return;

    var plans = new[]
    {
        new CoffeeXP_MIS.Models.Plan { Name = "Free Trial", Price = 0, BillingCycle = "monthly", MaxUsers = 5, IsActive = true },
        new CoffeeXP_MIS.Models.Plan { Name = "Starter", Price = 499, BillingCycle = "monthly", MaxUsers = 10, IsActive = true, Features = "[\"POS\",\"Inventory\",\"Reports\"]" },
        new CoffeeXP_MIS.Models.Plan { Name = "Pro", Price = 999, BillingCycle = "monthly", MaxUsers = 25, IsActive = true, Features = "[\"POS\",\"Inventory\",\"Reports\",\"Multi-location\"]" },
        new CoffeeXP_MIS.Models.Plan { Name = "Enterprise", Price = 1999, BillingCycle = "monthly", MaxUsers = 100, IsActive = true, Features = "[\"All features\",\"Priority support\"]" }
    };
    db.Plans.AddRange(plans);
    await db.SaveChangesAsync();
}

static async Task SeedIdentityDataAsync(IServiceProvider services, IWebHostEnvironment env)
{
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

    string[] roles = ["SuperAdmin", "Admin", "Manager", "Barista", "Accountant"];
    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));
    }

    // Default SuperAdmin user only in Development (avoid hardcoded credentials in production).
    if (!env.IsDevelopment())
        return;

    var superAdminEmail = "superadmin@coffeexp.local";
    var superAdminPassword = "SuperAdmin123!";
    var existingSuperAdmin = await userManager.FindByEmailAsync(superAdminEmail);
    if (existingSuperAdmin == null)
    {
        var user = new ApplicationUser
        {
            UserName = superAdminEmail,
            Email = superAdminEmail,
            EmailConfirmed = true
        };
        var result = await userManager.CreateAsync(user, superAdminPassword);
        if (result.Succeeded)
            await userManager.AddToRoleAsync(user, "SuperAdmin");
    }
    else if (!await userManager.IsInRoleAsync(existingSuperAdmin, "SuperAdmin"))
    {
        await userManager.AddToRoleAsync(existingSuperAdmin, "SuperAdmin");
    }
}

