using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Billing;

[Authorize(Roles = "Admin")]
public class CheckoutModel : PageModel
{
    private readonly ITenantProvider _tenantProvider;
    private readonly IPayMongoService _payMongo;
    private readonly ApplicationDbContext _db;
    private readonly ILogger<CheckoutModel> _logger;

    public CheckoutModel(ITenantProvider tenantProvider, IPayMongoService payMongo, ApplicationDbContext db, ILogger<CheckoutModel> logger)
    {
        _tenantProvider = tenantProvider;
        _payMongo = payMongo;
        _db = db;
        _logger = logger;
    }

    [BindProperty(SupportsGet = true)]
    public int PlanId { get; set; }
    public string PlanName { get; set; } = "";
    public decimal Amount { get; set; }
    public string BillingCycle { get; set; } = "";
    public int MaxUsers { get; set; }
    public string? CheckoutUrl { get; set; }
    public string? Error { get; set; }

    public async Task<IActionResult> OnGetAsync(int planId)
    {
        try
        {
            var bid = _tenantProvider.CurrentBusinessId;
            if (!bid.HasValue) return RedirectToPage("/NoBusinessAssigned");

            if (planId <= 0) return RedirectToPage("Index");

            var plan = await _db.Plans.AsNoTracking().FirstOrDefaultAsync(p => p.Id == planId && p.IsActive);
            if (plan == null || plan.Name == "Free Trial") return RedirectToPage("Index");

            PlanId = plan.Id;
            PlanName = plan.Name ?? "Plan";
            Amount = plan.Price;
            BillingCycle = plan.BillingCycle ?? "monthly";
            MaxUsers = plan.MaxUsers;
            return Page();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Checkout OnGet failed. PlanId={PlanId}", planId);
            Error = "Unable to load checkout. See logs for details.";
            return Page();
        }
    }

    public async Task<IActionResult> OnPostCreatePaymentAsync()
    {
        try
        {
            var bid = _tenantProvider.CurrentBusinessId;
            if (!bid.HasValue) return RedirectToPage("/NoBusinessAssigned");

            var plan = await _db.Plans.AsNoTracking().FirstOrDefaultAsync(p => p.Id == PlanId && p.IsActive);
            if (plan == null || plan.Name == "Free Trial") return RedirectToPage("Index");

            PlanId = plan.Id;
            PlanName = plan.Name ?? "Plan";
            Amount = plan.Price;
            BillingCycle = plan.BillingCycle ?? "monthly";
            MaxUsers = plan.MaxUsers;

            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var result = await _payMongo.CreatePaymentIntentAsync(
                Amount, bid.Value, plan.Id,
                successUrl: $"{baseUrl}/Billing?success=1&bid={bid.Value}&planId={plan.Id}",
                cancelUrl: $"{baseUrl}/Billing/Checkout?planId={PlanId}",
                planDisplayName: plan.Name ?? "Plan");

            if (!result.Success)
            {
                Error = result.Error ?? "Payment setup failed.";
                return Page();
            }

            if (!string.IsNullOrEmpty(result.CheckoutUrl))
                return Redirect(result.CheckoutUrl);

            Error = "PayMongo checkout URL not available. Configure PayMongo:SecretKey in appsettings.";
            return Page();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Checkout OnPostCreatePayment failed. PlanId={PlanId}", PlanId);
            Error = "Payment setup failed. Check the application logs for details.";
            return Page();
        }
    }
}
