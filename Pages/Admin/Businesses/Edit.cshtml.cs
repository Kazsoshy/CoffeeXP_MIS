using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Admin.Businesses;

[Authorize(Roles = "SuperAdmin")]
public class EditModel : PageModel
{
    private readonly ApplicationDbContext _db;

    public EditModel(ApplicationDbContext db)
    {
        _db = db;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        public int BusinessId { get; set; }

        [Required]
        [StringLength(200)]
        [Display(Name = "Business name")]
        public string BusinessName { get; set; } = string.Empty;

        [StringLength(50)]
        [Display(Name = "Subscription status")]
        public string SubscriptionStatus { get; set; } = "Active";
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var business = await _db.Businesses.AsNoTracking()
            .FirstOrDefaultAsync(b => b.BusinessId == id);
        if (business == null)
            return NotFound();

        Input = new InputModel
        {
            BusinessId = business.BusinessId,
            BusinessName = business.BusinessName,
            SubscriptionStatus = business.SubscriptionStatus ?? "Active"
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        var business = await _db.Businesses.FindAsync(Input.BusinessId);
        if (business == null)
            return NotFound();

        business.BusinessName = Input.BusinessName.Trim();
        business.SubscriptionStatus = string.IsNullOrWhiteSpace(Input.SubscriptionStatus) ? "Active" : Input.SubscriptionStatus.Trim();
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = "Business updated.";
        return RedirectToPage("Index");
    }
}
