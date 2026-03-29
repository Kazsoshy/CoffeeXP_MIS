using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Services;

public sealed class SubscriptionService : ISubscriptionService
{
    private readonly ApplicationDbContext _db;

    public SubscriptionService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<bool> IsSubscriptionActiveAsync(int businessId)
    {
        var status = await GetSubscriptionStatusAsync(businessId);
        return status?.IsActive ?? false;
    }

    public async Task<SubscriptionStatusDto?> GetSubscriptionStatusAsync(int businessId)
    {
        var business = await _db.Businesses.AsNoTracking()
            .Include(b => b.Subscriptions.OrderByDescending(s => s.StartedAt).Take(1))
            .ThenInclude(s => s.Plan)
            .FirstOrDefaultAsync(b => b.BusinessId == businessId);
        if (business == null) return null;

        var sub = business.Subscriptions.FirstOrDefault();
        var trialEndsAt = business.TrialEndsAt;
        var now = DateTime.UtcNow;

        if (sub == null)
            return new SubscriptionStatusDto("none", trialEndsAt, null, null, null, false);

        if (sub.Status == "active")
        {
            var active = sub.EndsAt == null || sub.EndsAt > now;
            return new SubscriptionStatusDto("active", trialEndsAt, sub.EndsAt, sub.Plan?.Name, sub.Plan?.Price,
                active);
        }

        if (sub.Status == "trial")
        {
            var trialActive = trialEndsAt != null && trialEndsAt > now;
            return new SubscriptionStatusDto("trial", trialEndsAt, sub.EndsAt, sub.Plan?.Name, sub.Plan?.Price,
                trialActive);
        }

        return new SubscriptionStatusDto(sub.Status, trialEndsAt, sub.EndsAt, sub.Plan?.Name, sub.Plan?.Price, false);
    }

    public async Task CreateTrialSubscriptionAsync(int businessId)
    {
        var plan = await _db.Plans.AsNoTracking().FirstOrDefaultAsync(p => p.Name == "Free Trial");
        if (plan == null)
        {
            plan = new Plan { Name = "Free Trial", Price = 0, BillingCycle = "monthly", MaxUsers = 5, IsActive = true };
            _db.Plans.Add(plan);
            await _db.SaveChangesAsync();
        }

        var business = await _db.Businesses.FindAsync(businessId);
        if (business == null) return;

        var trialEnd = DateTime.UtcNow.AddDays(14);
        business.TrialEndsAt = trialEnd;
        business.Status = "active";
        business.SubscriptionStatus = "Trial";

        var subscription = new Subscription
        {
            BusinessId = businessId,
            PlanId = plan.Id,
            Status = "trial",
            StartedAt = DateTime.UtcNow,
            EndsAt = trialEnd,
            PaymentProvider = "trial",
            PaymentReference = "14-day-free-trial"
        };
        _db.Subscriptions.Add(subscription);
        await _db.SaveChangesAsync();
    }

    public async Task ActivateSubscriptionAsync(int businessId, int planId, string paymentProvider, string paymentReference)
    {
        var plan = await _db.Plans.FindAsync(planId);
        if (plan == null) throw new ArgumentException("Plan not found.");

        var business = await _db.Businesses.FindAsync(businessId);
        if (business == null) throw new ArgumentException("Business not found.");

        var endsAt = plan.BillingCycle == "yearly"
            ? DateTime.UtcNow.AddYears(1)
            : DateTime.UtcNow.AddMonths(1);

        var subscription = new Subscription
        {
            BusinessId = businessId,
            PlanId = planId,
            Status = "active",
            StartedAt = DateTime.UtcNow,
            EndsAt = endsAt,
            PaymentProvider = paymentProvider,
            PaymentReference = paymentReference
        };
        _db.Subscriptions.Add(subscription);

        business.TrialEndsAt = null;
        business.SubscriptionStatus = "Active";
        business.Status = "active";

        await _db.SaveChangesAsync();
    }
}
