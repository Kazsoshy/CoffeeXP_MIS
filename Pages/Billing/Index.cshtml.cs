using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Billing;

[Authorize(Roles = "Admin")]
public class IndexModel : PageModel
{
    private readonly ITenantProvider _tenantProvider;
    private readonly ISubscriptionService _subscriptionService;
    private readonly Data.ApplicationDbContext _db;

    public IndexModel(ITenantProvider tenantProvider, ISubscriptionService subscriptionService, Data.ApplicationDbContext db)
    {
        _tenantProvider = tenantProvider;
        _subscriptionService = subscriptionService;
        _db = db;
    }

    public SubscriptionStatusDto? Status { get; set; }
    public List<PlanVm> Plans { get; set; } = new();
    public List<PaymentVm> Payments { get; set; } = new();

    public class PlanVm
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public decimal Price { get; set; }
        public string BillingCycle { get; set; } = "";
        public int MaxUsers { get; set; }
    }

    public class PaymentVm
    {
        public decimal Amount { get; set; }
        public string Status { get; set; } = "";
        public string? Reference { get; set; }
        public DateTime? PaidAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(int? success, int? bid, int? planId)
    {
        var currentBid = _tenantProvider.CurrentBusinessId;
        if (!currentBid.HasValue) return Page();

        // After PayMongo redirect: activate subscription from success URL so it works even when webhook didn't run (e.g. localhost).
        if (success == 1 && bid.HasValue && planId.HasValue && bid.Value == currentBid.Value)
        {
            var status = await _subscriptionService.GetSubscriptionStatusAsync(bid.Value);
            if (status?.IsActive != true)
            {
                try
                {
                    var plan = await _db.Plans.AsNoTracking().FirstOrDefaultAsync(pl => pl.Id == planId.Value);
                    await _subscriptionService.ActivateSubscriptionAsync(bid.Value, planId.Value, "paymongo", "success-redirect");
                    // Record payment so Super Admin sees monthly revenue and payment history (webhook only runs when URL is reachable).
                    if (plan != null && plan.Price > 0)
                    {
                        _db.Payments.Add(new Payment
                        {
                            BusinessId = bid.Value,
                            Amount = plan.Price,
                            Status = "completed",
                            PaymentMethod = "paymongo",
                            Reference = "success-redirect",
                            PaidAt = DateTime.UtcNow,
                            CreatedAt = DateTime.UtcNow
                        });
                        await _db.SaveChangesAsync();
                    }
                }
                catch
                {
                    // e.g. plan/business not found; ignore so we still show the page
                }
                return RedirectToPage("Index");
            }
        }

        Status = await _subscriptionService.GetSubscriptionStatusAsync(currentBid.Value);

        var plans = await _db.Plans.AsNoTracking().Where(p => p.IsActive).ToListAsync();
        Plans = plans.Select(p => new PlanVm { Id = p.Id, Name = p.Name, Price = p.Price, BillingCycle = p.BillingCycle, MaxUsers = p.MaxUsers }).ToList();

        var payments = await _db.Payments.AsNoTracking()
            .Where(p => p.BusinessId == currentBid.Value)
            .OrderByDescending(p => p.PaidAt ?? p.CreatedAt)
            .Take(50)
            .ToListAsync();
        Payments = payments.Select(p => new PaymentVm { Amount = p.Amount, Status = p.Status, Reference = p.Reference, PaidAt = p.PaidAt, CreatedAt = p.CreatedAt }).ToList();

        return Page();
    }
}
