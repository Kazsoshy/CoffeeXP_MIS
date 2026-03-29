using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Pages.Inventory;

[Authorize(Roles = "Barista")]
public class MyStockRequestsModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public MyStockRequestsModel(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public IList<StockRequest> StockRequests { get; set; } = new List<StockRequest>();

    public async Task OnGetAsync()
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return;

        StockRequests = await _context.StockRequests
            .Where(sr => sr.RequestedByUserId == userId)
            .Include(sr => sr.InventoryItem)
            .OrderByDescending(sr => sr.RequestedAt)
            .ToListAsync();
    }
}
