using CoffeeXP_MIS.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Admin.Payments;

[Authorize(Roles = "SuperAdmin")]
public class IndexModel : PageModel
{
    private const int PageSize = 20;
    private readonly ApplicationDbContext _db;

    public IndexModel(ApplicationDbContext db)
    {
        _db = db;
    }

    public List<PaymentVm> Payments { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int TotalPages => PageSize > 0 ? (TotalCount + PageSize - 1) / PageSize : 0;

    [BindProperty(SupportsGet = true)]
    public DateTime? DateFrom { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? DateTo { get; set; }

    public class PaymentVm
    {
        public decimal Amount { get; set; }
        public string Status { get; set; } = "";
        public string? Reference { get; set; }
        public DateTime? PaidAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public string CompanyName { get; set; } = "";
    }

    public async Task OnGetAsync(int page = 1)
    {
        PageNumber = page < 1 ? 1 : page;
        var today = DateTime.UtcNow.Date;
        var dateFrom = (DateFrom ?? today.AddDays(-90)).Date;
        var dateTo = (DateTo ?? today).Date;
        if (dateTo < dateFrom) dateTo = dateFrom;
        DateFrom = dateFrom;
        DateTo = dateTo;
        var rangeEnd = dateTo.AddDays(1);

        var query = _db.Payments.AsNoTracking()
            .Include(p => p.Business)
            .Where(p => (p.PaidAt >= dateFrom && p.PaidAt < rangeEnd) || (p.PaidAt == null && p.CreatedAt >= dateFrom && p.CreatedAt < rangeEnd))
            .OrderByDescending(p => p.PaidAt ?? p.CreatedAt);

        TotalCount = await query.CountAsync();
        Payments = await query
            .Skip((PageNumber - 1) * PageSize)
            .Take(PageSize)
            .Select(p => new PaymentVm
            {
                Amount = p.Amount,
                Status = p.Status,
                Reference = p.Reference,
                PaidAt = p.PaidAt,
                CreatedAt = p.CreatedAt,
                CompanyName = p.Business != null ? p.Business.BusinessName : "—"
            })
            .ToListAsync();
    }
}
