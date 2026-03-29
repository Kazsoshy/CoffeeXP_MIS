using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Admin.Businesses;

[Authorize(Roles = "SuperAdmin")]
public class BillingModel : PageModel
{
    private readonly ApplicationDbContext _db;
    private readonly ISubscriptionService _subscriptionService;

    public BillingModel(ApplicationDbContext db, ISubscriptionService subscriptionService)
    {
        _db = db;
        _subscriptionService = subscriptionService;
    }

    public int BusinessId { get; set; }
    public string BusinessName { get; set; } = "";
    public SubscriptionStatusDto? SubscriptionStatus { get; set; }
    public List<PaymentVm> Payments { get; set; } = new();

    public class PaymentVm
    {
        public decimal Amount { get; set; }
        public string Status { get; set; } = "";
        public string? Reference { get; set; }
        public DateTime? PaidAt { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(int businessId)
    {
        var business = await _db.Businesses.AsNoTracking().FirstOrDefaultAsync(b => b.BusinessId == businessId);
        if (business == null) return NotFound();

        BusinessId = business.BusinessId;
        BusinessName = business.BusinessName;
        SubscriptionStatus = await _subscriptionService.GetSubscriptionStatusAsync(businessId);

        var payments = await _db.Payments.AsNoTracking()
            .Where(p => p.BusinessId == businessId)
            .OrderByDescending(p => p.PaidAt ?? p.CreatedAt)
            .Take(50)
            .ToListAsync();
        Payments = payments.Select(p => new PaymentVm { Amount = p.Amount, Status = p.Status, Reference = p.Reference, PaidAt = p.PaidAt }).ToList();

        return Page();
    }
}
