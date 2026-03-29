using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Pages.InventoryItems;

[Authorize(Roles = "Manager,Admin")]
public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public IndexModel(ApplicationDbContext context) => _context = context;

    public IList<InventoryItem> InventoryItems { get; set; } = new List<InventoryItem>();

    public async Task OnGetAsync()
    {
        InventoryItems = await _context.InventoryItems.OrderBy(i => i.ItemName).ToListAsync();
    }
}
