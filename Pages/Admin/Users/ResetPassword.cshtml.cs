using System.ComponentModel.DataAnnotations;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Admin.Users;

[Authorize(Roles = "SuperAdmin,Admin")]
public class ResetPasswordModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _db;
    private readonly ITenantProvider _tenantProvider;

    public ResetPasswordModel(UserManager<ApplicationUser> userManager, ApplicationDbContext db, ITenantProvider tenantProvider)
    {
        _userManager = userManager;
        _db = db;
        _tenantProvider = tenantProvider;
    }

    public string? UserEmail { get; set; }
    public string? UserId { get; set; }

    [BindProperty]
    [DataType(DataType.Password)]
    [Required]
    [StringLength(100, MinimumLength = 6)]
    [Display(Name = "New password")]
    public string NewPassword { get; set; } = string.Empty;

    [BindProperty]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm new password")]
    [Compare("NewPassword")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(string id)
    {
        if (string.IsNullOrEmpty(id)) return NotFound();
        var user = await GetUserForResetAsync(id);
        if (user == null) return NotFound();
        UserId = user.Id;
        UserEmail = user.Email;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string id)
    {
        if (string.IsNullOrEmpty(id)) return NotFound();
        var user = await GetUserForResetAsync(id);
        if (user == null) return NotFound();
        UserId = user.Id;
        UserEmail = user.Email;

        if (!ModelState.IsValid)
            return Page();

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, NewPassword);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors)
                ModelState.AddModelError(string.Empty, e.Description);
            return Page();
        }

        TempData["UserMessage"] = "Password has been reset.";
        return RedirectToPage("Index");
    }

    private async Task<ApplicationUser?> GetUserForResetAsync(string id)
    {
        var query = _db.Users.AsQueryable();
        if (!User.IsInRole("SuperAdmin"))
            query = query.Where(u => u.BusinessId == _tenantProvider.CurrentBusinessId);
        var user = await query.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return null;
        if (!User.IsInRole("SuperAdmin") && user.BusinessId != _tenantProvider.CurrentBusinessId)
            return null;
        return user;
    }
}
