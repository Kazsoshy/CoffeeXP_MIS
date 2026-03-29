using System.Linq;
using System.Threading.Tasks;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Admin.Businesses;

[Authorize(Roles = "SuperAdmin")]
public class DetailsModel : PageModel
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public DetailsModel(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public Business Business { get; set; } = null!;
    public string? PlanName { get; set; }
    public int AdminCount { get; set; }
    public int UserCount { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var business = await _db.Businesses.AsNoTracking()
            .Include(b => b.Subscriptions.OrderByDescending(s => s.StartedAt).Take(1))
            .ThenInclude(s => s.Plan)
            .FirstOrDefaultAsync(b => b.BusinessId == id);
        if (business == null) return NotFound();

        Business = business;
        PlanName = business.Subscriptions.FirstOrDefault()?.Plan?.Name;

        var users = await _db.Users.Where(u => u.BusinessId == id).ToListAsync();
        UserCount = users.Count;
        foreach (var u in users)
        {
            if (await _userManager.IsInRoleAsync(u, "Admin")) AdminCount++;
        }

        return Page();
    }
}
