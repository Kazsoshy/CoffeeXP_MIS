using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Authorization;
using CoffeeXP_MIS.Models;
using Microsoft.AspNetCore.Identity;

namespace CoffeeXP_MIS.Pages
{
    public class IndexModel : PageModel
    {
        private readonly ILogger<IndexModel> _logger;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public IndexModel(ILogger<IndexModel> logger, UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            _logger = logger;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public async Task<IActionResult> OnGet()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                var identityUser = await _userManager.GetUserAsync(User);
                if (identityUser != null)
                {
                    var roles = await _userManager.GetRolesAsync(identityUser);
                    
                    // Role-based redirects
                    if (roles.Contains("Barista"))
                    {
                        return RedirectToPage("/POS/Index");
                    }
                    else if (roles.Contains("Accountant"))
                    {
                        return RedirectToPage("/Accountant/Dashboard");
                    }
                    else if (roles.Contains("SuperAdmin"))
                    {
                        return RedirectToPage("/Admin/SuperAdminDashboard");
                    }
                    else if (roles.Contains("Admin"))
                    {
                        return RedirectToPage("/Admin/Dashboard");
                    }
                    else if (roles.Contains("Manager"))
                    {
                        return RedirectToPage("/Manager/Dashboard");
                    }
                }
            }

            return Page();
        }
    }
}
