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
public class EditModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _db;
    private readonly ITenantProvider _tenantProvider;

    public EditModel(UserManager<ApplicationUser> userManager, ApplicationDbContext db, ITenantProvider tenantProvider)
    {
        _userManager = userManager;
        _db = db;
        _tenantProvider = tenantProvider;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? DisplayName { get; set; }
    public string? Id { get; set; }

    public class InputModel
    {
        [MaxLength(100)]
        public string? FirstName { get; set; }

        [MaxLength(100)]
        public string? LastName { get; set; }

        [Phone]
        [Display(Name = "Phone")]
        public string? PhoneNumber { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(string id)
    {
        if (string.IsNullOrEmpty(id)) return NotFound();
        var user = await LoadUserAsync(id);
        if (user == null) return NotFound();
        var currentUserId = _userManager.GetUserId(User);
        if (currentUserId == user.Id)
            return RedirectToPage("Details", new { id });

        Id = user.Id;
        DisplayName = user.DisplayName;
        Input.FirstName = user.FirstName;
        Input.LastName = user.LastName;
        Input.PhoneNumber = user.PhoneNumber;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string id)
    {
        if (string.IsNullOrEmpty(id)) return NotFound();
        var user = await LoadUserAsync(id);
        if (user == null) return NotFound();
        var currentUserId = _userManager.GetUserId(User);
        if (currentUserId == user.Id)
            return Forbid();

        Id = user.Id;
        DisplayName = user.DisplayName;

        if (!ModelState.IsValid)
            return Page();

        user.FirstName = Input.FirstName?.Trim();
        user.LastName = Input.LastName?.Trim();
        user.PhoneNumber = Input.PhoneNumber?.Trim();
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors)
                ModelState.AddModelError(string.Empty, e.Description);
            return Page();
        }

        TempData["UserMessage"] = "Profile updated.";
        return RedirectToPage("Details", new { id });
    }

    private async Task<ApplicationUser?> LoadUserAsync(string id)
    {
        var query = _db.Users.AsQueryable();
        if (!User.IsInRole("SuperAdmin"))
            query = query.Where(u => u.BusinessId == _tenantProvider.CurrentBusinessId);
        var user = await query.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == id);
        if (user != null && !User.IsInRole("SuperAdmin") && user.BusinessId != _tenantProvider.CurrentBusinessId)
            return null;
        return user;
    }
}
