using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using CoffeeXP_MIS.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CoffeeXP_MIS.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Admin
{
    /// <summary>
    /// System overview for Super Admin only. Focus: governance and control, not daily operations.
    /// No sales, inventory, or menu details.
    /// </summary>
    [Authorize(Roles = "SuperAdmin")]
    public class SuperAdminDashboardModel : PageModel
    {
        private const int ActivityPageSize = 10;

        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public SuperAdminDashboardModel(ApplicationDbContext context, UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        /// <summary>Number of Admin-role accounts (what Super Admin monitors).</summary>
        public int TotalUsers { get; set; }
        public int TotalCompanies { get; set; }
        public int ActiveSubscriptions { get; set; }
        public int TrialCompanies { get; set; }
        public decimal MonthlyRevenue { get; set; }
        public int ActiveUsersToday { get; set; }
        public int AuditLogCountToday { get; set; }
        public int AuditLogCountTotal { get; set; }
        public string SystemStatus { get; set; } = "Operational";
        public string? DataDiagnostic { get; set; }
        public List<AuditEntryViewModel> RecentActivity { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public DateTime? DateFrom { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? DateTo { get; set; }

        public int ActivityPageNumber { get; set; } = 1;
        public int ActivityTotalCount { get; set; }
        public int ActivityTotalPages => ActivityPageSize > 0 ? (ActivityTotalCount + ActivityPageSize - 1) / ActivityPageSize : 0;

        /// <summary>JSON for Chart.js: revenue by day in selected range.</summary>
        public string RevenueByDayJson { get; set; } = "[]";
        /// <summary>JSON for Chart.js: audit count by day in selected range.</summary>
        public string AuditByDayJson { get; set; } = "[]";

        public class AuditEntryViewModel
        {
            public DateTime LogDate { get; set; }
            public string UserEmail { get; set; } = string.Empty;
            public string Action { get; set; } = string.Empty;
        }

        public async Task OnGetAsync(int page = 1)
        {
            var today = DateTime.UtcNow.Date;
            var defaultFrom = today.AddDays(-30);
            var defaultTo = today;
            var dateFrom = (DateFrom ?? defaultFrom).Date;
            var dateTo = (DateTo ?? defaultTo).Date;
            if (dateTo < dateFrom) dateTo = dateFrom;
            DateFrom = dateFrom;
            DateTo = dateTo;
            var rangeEnd = dateTo.AddDays(1);

            ActivityPageNumber = page < 1 ? 1 : page;

            var adminRole = await _roleManager.FindByNameAsync("Admin");
            TotalUsers = adminRole != null
                ? await _context.UserRoles.CountAsync(ur => ur.RoleId == adminRole.Id)
                : 0;

            TotalCompanies = await _context.Businesses.CountAsync();
            var now = DateTime.UtcNow;
            TrialCompanies = await _context.Businesses.CountAsync(b => b.TrialEndsAt != null && b.TrialEndsAt > now);
            ActiveSubscriptions = await _context.Subscriptions.CountAsync(s => s.Status == "active" && (s.EndsAt == null || s.EndsAt > now));
            var startOfMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            MonthlyRevenue = await _context.Payments
                .Where(p => p.Status == "completed" && p.PaidAt >= startOfMonth && p.PaidAt < startOfMonth.AddMonths(1))
                .SumAsync(p => p.Amount);

            var activeUserIdsToday = await _context.AuditLogs
                .Where(a => a.LogDate >= today && a.LogDate < today.AddDays(1))
                .Select(a => a.UserId)
                .Distinct()
                .ToListAsync();
            ActiveUsersToday = activeUserIdsToday.Count;

            AuditLogCountToday = await _context.AuditLogs
                .CountAsync(a => a.LogDate >= today && a.LogDate < today.AddDays(1));
            AuditLogCountTotal = await _context.AuditLogs.CountAsync();

            try
            {
                await _context.Database.CanConnectAsync();
                SystemStatus = "Operational";
            }
            catch
            {
                SystemStatus = "Database connection issue";
            }

            var dbName = _context.Database.GetDbConnection().Database ?? "?";
            DataDiagnostic = $"DB: {dbName} | Admin accounts: {TotalUsers} | Audit entries (total): {AuditLogCountTotal}";

            // Recent activity: filter by date range, paginate
            var activityQuery = _context.AuditLogs
                .Where(a => a.LogDate >= dateFrom && a.LogDate < rangeEnd)
                .OrderByDescending(a => a.LogDate);
            ActivityTotalCount = await activityQuery.CountAsync();
            var recent = await activityQuery
                .Skip((ActivityPageNumber - 1) * ActivityPageSize)
                .Take(ActivityPageSize)
                .ToListAsync();
            var userIds = recent.Select(a => a.UserId).Distinct().ToList();
            var userMap = new Dictionary<string, string>();
            foreach (var uid in userIds)
            {
                var user = await _userManager.FindByIdAsync(uid);
                userMap[uid] = user?.Email ?? user?.UserName ?? "—";
            }
            RecentActivity = recent.Select(a => new AuditEntryViewModel
            {
                LogDate = a.LogDate,
                UserEmail = userMap.GetValueOrDefault(a.UserId, "—"),
                Action = a.Action
            }).ToList();

            // Chart data: revenue by day (completed payments in range)
            var paymentsInRange = await _context.Payments
                .Where(p => p.Status == "completed" && ((p.PaidAt != null && p.PaidAt >= dateFrom && p.PaidAt < rangeEnd) || (p.PaidAt == null && p.CreatedAt >= dateFrom && p.CreatedAt < rangeEnd)))
                .Select(p => new { D = p.PaidAt ?? p.CreatedAt, p.Amount })
                .ToListAsync();
            var revenueByDay = paymentsInRange
                .GroupBy(p => p.D.Date)
                .Select(g => new { date = g.Key.ToString("yyyy-MM-dd"), total = g.Sum(p => p.Amount) })
                .OrderBy(x => x.date)
                .ToList();
            RevenueByDayJson = JsonSerializer.Serialize(revenueByDay);

            // Chart data: audit count by day in range
            var auditLogsInRange = await _context.AuditLogs
                .Where(a => a.LogDate >= dateFrom && a.LogDate < rangeEnd)
                .Select(a => new { a.LogDate })
                .ToListAsync();
            var auditByDay = auditLogsInRange
                .GroupBy(a => a.LogDate.Date)
                .Select(g => new { date = g.Key.ToString("yyyy-MM-dd"), count = g.Count() })
                .OrderBy(x => x.date)
                .ToList();
            AuditByDayJson = JsonSerializer.Serialize(auditByDay);
        }
    }
}
