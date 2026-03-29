using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Pages.Admin.AuditLogs;

[Authorize(Roles = "Admin,SuperAdmin")]
public class IndexModel : PageModel
{
    private const int PageSize = 20;
    private readonly ApplicationDbContext _context;

    public IndexModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public IList<AuditLogViewModel> Logs { get; set; } = new List<AuditLogViewModel>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int TotalPages => PageSize > 0 ? (TotalCount + PageSize - 1) / PageSize : 0;

    [BindProperty(SupportsGet = true)]
    public DateTime? DateFrom { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? DateTo { get; set; }

    public class AuditLogViewModel
    {
        public int AuditId { get; set; }
        public string UserEmail { get; set; } = "—";
        public string Action { get; set; } = string.Empty;
        public DateTime LogDate { get; set; }
    }

    public async Task OnGetAsync(int page = 1)
    {
        PageNumber = page < 1 ? 1 : page;
        var today = DateTime.UtcNow.Date;
        var dateFrom = (DateFrom ?? today.AddDays(-30)).Date;
        var dateTo = (DateTo ?? today).Date;
        if (dateTo < dateFrom) dateTo = dateFrom;
        DateFrom = dateFrom;
        DateTo = dateTo;
        var rangeEnd = dateTo.AddDays(1);

        var query = _context.AuditLogs
            .Where(a => a.LogDate >= dateFrom && a.LogDate < rangeEnd)
            .OrderByDescending(a => a.LogDate);

        TotalCount = await query.CountAsync();
        var list = await query
            .Skip((PageNumber - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        var userIds = list.Select(a => a.UserId).Distinct().ToList();
        var users = userIds.Count > 0
            ? await _context.Users.Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Email ?? u.UserName ?? "—")
            : new Dictionary<string, string>();

        Logs = list.Select(a => new AuditLogViewModel
        {
            AuditId = a.AuditId,
            UserEmail = users.GetValueOrDefault(a.UserId, "—"),
            Action = a.Action,
            LogDate = a.LogDate
        }).ToList();
    }
}
