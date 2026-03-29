using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Admin.Businesses;

[Authorize(Roles = "SuperAdmin")]
public class CreateAdminModel : PageModel
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuditService _auditService;

    public CreateAdminModel(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IAuditService auditService)
    {
        _db = db;
        _userManager = userManager;
        _auditService = auditService;
    }

    public string BusinessName { get; set; } = string.Empty;
    public int BusinessId { get; set; }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 8)]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare("Password", ErrorMessage = "Password and confirmation do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public async Task<IActionResult> OnGetAsync(int businessId)
    {
        var business = await _db.Businesses.FindAsync(businessId);
        if (business == null)
            return NotFound();

        BusinessId = businessId;
        BusinessName = business.BusinessName;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int businessId)
    {
        var business = await _db.Businesses.FindAsync(businessId);
        if (business == null)
            return NotFound();

        BusinessId = businessId;
        BusinessName = business.BusinessName;

        if (!ModelState.IsValid)
            return Page();

        var user = new ApplicationUser
        {
            UserName = Input.Email,
            Email = Input.Email,
            EmailConfirmed = true,
            BusinessId = businessId
        };

        var result = await _userManager.CreateAsync(user, Input.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return Page();
        }

        await _userManager.AddToRoleAsync(user, "Admin");

        var currentUserId = _userManager.GetUserId(User);
        if (!string.IsNullOrEmpty(currentUserId))
            await _auditService.LogAsync(currentUserId, $"AdminCreated: {user.Email} for business {business.BusinessName} (ID: {businessId})");

        TempData["SuccessMessage"] = "Admin user created for " + business.BusinessName + ".";
        return RedirectToPage("Index");
    }
}
