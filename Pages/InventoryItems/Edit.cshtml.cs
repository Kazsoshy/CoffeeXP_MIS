using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Pages.InventoryItems;

[Authorize(Roles = "Admin")]
public class EditModel : PageModel
{
    private readonly ApplicationDbContext _context;
    public EditModel(ApplicationDbContext context) => _context = context;

    [BindProperty]
    public InventoryItem InventoryItem { get; set; } = default!;

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id == null) return NotFound();
        var item = await _context.InventoryItems.FindAsync(id);
        if (item == null) return NotFound();
        InventoryItem = item;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var existing = await _context.InventoryItems.FirstOrDefaultAsync(i => i.InventoryItemId == InventoryItem.InventoryItemId);
        if (existing == null) return NotFound();
        existing.ItemName = InventoryItem.ItemName;
        existing.Unit = InventoryItem.Unit;
        existing.ReorderLevel = InventoryItem.ReorderLevel;
        existing.UnitCost = InventoryItem.UnitCost;
        try { await _context.SaveChangesAsync(); }
        catch (DbUpdateException) { throw; }
        TempData["SuccessMessage"] = "Updated.";
        return RedirectToPage("./Index");
    }
}
