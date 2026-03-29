using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CoffeeXP_MIS.Pages.Admin.Businesses;

[Authorize(Roles = "SuperAdmin")]
public class CreateModel : PageModel
{
    private readonly ApplicationDbContext _db;
    private readonly ISubscriptionService _subscriptionService;

    public CreateModel(ApplicationDbContext db, ISubscriptionService subscriptionService)
    {
        _db = db;
        _subscriptionService = subscriptionService;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required]
        [StringLength(200)]
        [Display(Name = "Business name")]
        public string BusinessName { get; set; } = string.Empty;

        [EmailAddress]
        [Display(Name = "Company email")]
        public string? Email { get; set; }
    }

    public IActionResult OnGet()
    {
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        var business = new Business
        {
            BusinessName = Input.BusinessName.Trim(),
            Email = string.IsNullOrWhiteSpace(Input.Email) ? null : Input.Email.Trim(),
            Status = "active",
            SubscriptionStatus = "Trial",
            CreatedAt = DateTime.UtcNow
        };
        _db.Businesses.Add(business);
        await _db.SaveChangesAsync();

        await _subscriptionService.CreateTrialSubscriptionAsync(business.BusinessId);

        TempData["SuccessMessage"] = "Company created with 14-day free trial. Assign a Company Admin to get started.";
        return RedirectToPage("Index");
    }
}
