using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Pages.Products;

[Authorize(Roles = "Admin")]
public class IngredientsModel : PageModel
{
    private readonly ApplicationDbContext _context;
    public IngredientsModel(ApplicationDbContext context) => _context = context;

    public Product Product { get; set; } = default!;
    public IList<ProductIngredient> Ingredients { get; set; } = new List<ProductIngredient>();
    public SelectList InventoryItemList { get; set; } = default!;

    [BindProperty]
    public AddIngredientInput AddInput { get; set; } = new();

    public class AddIngredientInput
    {
        public int InventoryItemId { get; set; }
        [Range(0.0001, 10000)]
        public decimal QuantityRequired { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id == null) return NotFound();
        var product = await _context.Products.Include(p => p.Category)
            .Include(p => p.ProductIngredients).ThenInclude(pi => pi.InventoryItem)
            .FirstOrDefaultAsync(m => m.ProductId == id);
        if (product == null) return NotFound();
        Product = product;
        Ingredients = product.ProductIngredients.OrderBy(pi => pi.InventoryItem!.ItemName).ToList();
        var items = await _context.InventoryItems.OrderBy(i => i.ItemName).ToListAsync();
        var usedIds = Ingredients.Select(pi => pi.InventoryItemId).ToHashSet();
        var available = items.Where(i => !usedIds.Contains(i.InventoryItemId)).ToList();
        InventoryItemList = new SelectList(available, "InventoryItemId", "ItemName");
        return Page();
    }

    public async Task<IActionResult> OnPostAddAsync(int? id)
    {
        if (id == null) return NotFound();
        var product = await _context.Products.Include(p => p.ProductIngredients).FirstOrDefaultAsync(m => m.ProductId == id);
        if (product == null) return NotFound();
        Product = product;
        if (await _context.ProductIngredients.AnyAsync(pi => pi.ProductId == id && pi.InventoryItemId == AddInput.InventoryItemId))
            ModelState.AddModelError(string.Empty, "This ingredient is already added.");
        if (!ModelState.IsValid) { await LoadPageData(id.Value); return Page(); }
        _context.ProductIngredients.Add(new ProductIngredient { ProductId = product.ProductId, InventoryItemId = AddInput.InventoryItemId, QuantityRequired = AddInput.QuantityRequired });
        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Ingredient added.";
        return RedirectToPage(new { id = id });
    }

    public async Task<IActionResult> OnPostRemoveAsync(int? id, int? ingredientId)
    {
        if (id == null || ingredientId == null) return NotFound();
        var pi = await _context.ProductIngredients.FirstOrDefaultAsync(x => x.ProductIngredientId == ingredientId && x.ProductId == id);
        if (pi != null) { _context.ProductIngredients.Remove(pi); await _context.SaveChangesAsync(); TempData["SuccessMessage"] = "Ingredient removed."; }
        return RedirectToPage(new { id = id });
    }

    private async Task LoadPageData(int productId)
    {
        var product = await _context.Products.Include(p => p.ProductIngredients).ThenInclude(pi => pi.InventoryItem).FirstOrDefaultAsync(m => m.ProductId == productId);
        if (product != null) { Product = product; Ingredients = product.ProductIngredients.OrderBy(pi => pi.InventoryItem!.ItemName).ToList(); }
        var items = await _context.InventoryItems.OrderBy(i => i.ItemName).ToListAsync();
        var usedIds = Ingredients.Select(pi => pi.InventoryItemId).ToHashSet();
        InventoryItemList = new SelectList(items.Where(i => !usedIds.Contains(i.InventoryItemId)), "InventoryItemId", "ItemName");
    }
}
