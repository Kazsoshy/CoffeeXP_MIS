using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Pages.InventoryItems;

[Authorize(Roles = "Admin")]
public class DeleteModel : PageModel
{
    private readonly ApplicationDbContext _context;
    public DeleteModel(ApplicationDbContext context) => _context = context;

    [BindProperty]
    public InventoryItem InventoryItem { get; set; } = default!;

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id == null) return NotFound();
        var item = await _context.InventoryItems.FirstOrDefaultAsync(m => m.InventoryItemId == id);
        if (item == null) return NotFound();
        InventoryItem = item;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        if (id == null) return NotFound();
        var item = await _context.InventoryItems.FindAsync(id);
        if (item != null)
        {
            if (await _context.ProductIngredients.AnyAsync(pi => pi.InventoryItemId == id))
            {
                TempData["ErrorMessage"] = "Cannot delete: item is used in product recipes.";
                return RedirectToPage("./Index");
            }
            _context.InventoryItems.Remove(item);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Deleted.";
        }
        return RedirectToPage("./Index");
    }
}
