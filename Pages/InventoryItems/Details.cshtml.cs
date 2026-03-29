using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Pages.InventoryItems;

[Authorize(Roles = "Manager,Admin")]
public class DetailsModel : PageModel
{
    private readonly ApplicationDbContext _context;
    public DetailsModel(ApplicationDbContext context) => _context = context;

    public InventoryItem InventoryItem { get; set; } = default!;

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id == null) return NotFound();
        var item = await _context.InventoryItems
            .Include(i => i.ProductIngredients)
            .ThenInclude(pi => pi.Product)
            .FirstOrDefaultAsync(m => m.InventoryItemId == id);
        if (item == null) return NotFound();
        InventoryItem = item;
        return Page();
    }
}
