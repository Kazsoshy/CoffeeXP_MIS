using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using CoffeeXP_MIS.Services;
using CoffeeXP_MIS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CoffeeXP_MIS.Pages.Admin.Users;

[Authorize(Roles = "SuperAdmin,Admin")]
public class EditRolesModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IAuditService _auditService;

    public EditRolesModel(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager, IAuditService auditService)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _auditService = auditService;
    }

    public string UserId { get; set; } = string.Empty;

    public string? Email { get; set; }

    [BindProperty]
    public List<RoleSelection> Roles { get; set; } = new();

    public class RoleSelection
    {
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Assigned")]
        public bool Selected { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return NotFound();
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        UserId = user.Id;
        Email = user.Email;

        var userRoles = await _userManager.GetRolesAsync(user);
        // Admin cannot edit SuperAdmin or Admin users; only SuperAdmin can.
        if (!User.IsInRole("SuperAdmin"))
        {
            if (userRoles.Contains("SuperAdmin") || userRoles.Contains("Admin"))
                return Forbid();
        }

        var allRoles = _roleManager.Roles.Select(r => r.Name!).ToList();
        // Admin cannot assign SuperAdmin or Admin; only SuperAdmin can.
        if (!User.IsInRole("SuperAdmin"))
            allRoles = allRoles.Where(r => r != "SuperAdmin" && r != "Admin").ToList();

        Roles = allRoles
            .Select(r => new RoleSelection
            {
                Name = r,
                Selected = userRoles.Contains(r)
            })
            .ToList();

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return NotFound();
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        var existingRoles = await _userManager.GetRolesAsync(user);
        if (!User.IsInRole("SuperAdmin") && existingRoles.Contains("SuperAdmin"))
        {
            return Forbid();
        }
        if (!User.IsInRole("SuperAdmin") && existingRoles.Contains("Admin"))
        {
            return Forbid();
        }

        var selectedRoles = Roles.Where(r => r.Selected).Select(r => r.Name).ToList();
        if (!User.IsInRole("SuperAdmin") && selectedRoles.Contains("SuperAdmin"))
        {
            ModelState.AddModelError(string.Empty, "You do not have permission to assign the SuperAdmin role.");
            await OnGetAsync(id);
            return Page();
        }
        if (!User.IsInRole("SuperAdmin") && selectedRoles.Contains("Admin"))
        {
            ModelState.AddModelError(string.Empty, "Only Super Admin can assign the Admin role.");
            await OnGetAsync(id);
            return Page();
        }

        var rolesToAdd = selectedRoles.Except(existingRoles).ToList();
        var rolesToRemove = existingRoles.Except(selectedRoles).ToList();

        if (rolesToAdd.Any())
        {
            await _userManager.AddToRolesAsync(user, rolesToAdd);
        }

        if (rolesToRemove.Any())
        {
            await _userManager.RemoveFromRolesAsync(user, rolesToRemove);
        }

        var currentUserId = _userManager.GetUserId(User);
        if (!string.IsNullOrEmpty(currentUserId))
        {
            var rolesDesc = string.Join(", ", selectedRoles);
            await _auditService.LogAsync(currentUserId, $"RolesUpdated: {user.Email} -> [{rolesDesc}]");
        }

        TempData["SuccessMessage"] = "Roles updated successfully.";
        return RedirectToPage("Index");
    }
}

