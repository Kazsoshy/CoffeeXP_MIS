using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Services;
using CoffeeXP_MIS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Admin.Users;

[Authorize(Roles = "SuperAdmin,Admin")]
public class CreateModel : PageModel
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IAuditService _auditService;
    private readonly ITenantProvider _tenantProvider;

    public CreateModel(ApplicationDbContext db, UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager, IAuditService auditService, ITenantProvider tenantProvider)
    {
        _db = db;
        _userManager = userManager;
        _roleManager = roleManager;
        _auditService = auditService;
        _tenantProvider = tenantProvider;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    /// <summary>When true, Super Admin sees only "Company Admin" vs "Super Admin" (no Barista/Manager/Accountant).</summary>
    public bool IsSuperAdminCreating => User.IsInRole("SuperAdmin");

    public SelectList AvailableRoles { get; private set; } = default!;
    public SelectList? Businesses { get; private set; }

    public class InputModel
    {
        [Required]
        [Display(Name = "First name")]
        [StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Last name")]
        [StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [Display(Name = "Email address")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Contact number")]
        [Phone]
        [StringLength(20)]
        public string? PhoneNumber { get; set; }

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
        [Display(Name = "Confirm password")]
        public string ConfirmPassword { get; set; } = string.Empty;

        /// <summary>For Super Admin: true = create Super Admin, false = create Company Admin. Ignored when creator is Admin.</summary>
        [Display(Name = "Create as Super Admin (platform administrator)")]
        public bool CreateAsSuperAdmin { get; set; }

        /// <summary>Role name. For Super Admin creator: set from CreateAsSuperAdmin. For Admin creator: Barista/Manager/Accountant.</summary>
        [Display(Name = "Role")]
        public string Role { get; set; } = string.Empty;

        [Display(Name = "Business")]
        public int? BusinessId { get; set; }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        LoadRoles();
        await LoadBusinessesAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        LoadRoles();
        await LoadBusinessesAsync();

        if (!ModelState.IsValid)
            return Page();

        string role;
        int? businessId;

        if (User.IsInRole("SuperAdmin"))
        {
            role = Input.CreateAsSuperAdmin ? "SuperAdmin" : "Admin";
            if (role == "Admin")
            {
                if (!Input.BusinessId.HasValue || Input.BusinessId.Value == 0)
                {
                    ModelState.AddModelError(string.Empty, "Please select a business for the Company Admin.");
                    return Page();
                }
                var businessExists = await _db.Businesses.AnyAsync(b => b.BusinessId == Input.BusinessId.Value);
                if (!businessExists)
                {
                    ModelState.AddModelError(string.Empty, "Selected business not found.");
                    return Page();
                }
            }
            businessId = role == "Admin" ? Input.BusinessId : null;
        }
        else
        {
            if (string.Equals(Input.Role, "SuperAdmin", StringComparison.OrdinalIgnoreCase) || string.Equals(Input.Role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(string.Empty, "Only Super Admin can create Admin or Super Admin accounts.");
                return Page();
            }
            if (string.IsNullOrWhiteSpace(Input.Role))
            {
                ModelState.AddModelError(string.Empty, "Please select a role for the user.");
                return Page();
            }
            role = Input.Role;
            businessId = _tenantProvider.CurrentBusinessId;
        }

        var user = new ApplicationUser
        {
            UserName = Input.Email,
            Email = Input.Email,
            EmailConfirmed = true,
            FirstName = Input.FirstName?.Trim(),
            LastName = Input.LastName?.Trim(),
            PhoneNumber = Input.PhoneNumber?.Trim(),
            BusinessId = businessId
        };

        var result = await _userManager.CreateAsync(user, Input.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return Page();
        }

        if (!string.IsNullOrWhiteSpace(role))
            await _userManager.AddToRoleAsync(user, role);

        var currentUserId = _userManager.GetUserId(User);
        if (!string.IsNullOrEmpty(currentUserId))
            await _auditService.LogAsync(currentUserId, $"UserCreated: {user.Email} ({user.FirstName} {user.LastName}, Role: {role})");

        if (User.IsInRole("SuperAdmin"))
        {
            if (role == "Admin")
                TempData["SuccessMessage"] = "Company Admin created. They can log in with their email and password to manage their assigned business.";
            else
                TempData["SuccessMessage"] = "Super Admin created. They have full platform access.";
        }
        else
            TempData["SuccessMessage"] = "User created and assigned to your business. They can log in to use the system.";
        return RedirectToPage("Index");
    }

    private void LoadRoles()
    {
        if (User.IsInRole("SuperAdmin"))
            AvailableRoles = new SelectList(new[] { "Admin", "SuperAdmin" });
        else
        {
            var roles = _roleManager.Roles
                .Where(r => r.Name != "SuperAdmin" && r.Name != "Admin")
                .Select(r => r.Name!)
                .ToList();
            AvailableRoles = new SelectList(roles);
        }
    }

    private async Task LoadBusinessesAsync()
    {
        if (!User.IsInRole("SuperAdmin"))
            return;
        var list = await _db.Businesses.OrderBy(b => b.BusinessName).Select(b => new { b.BusinessId, b.BusinessName }).ToListAsync();
        Businesses = new SelectList(list, "BusinessId", "BusinessName");
    }
}
