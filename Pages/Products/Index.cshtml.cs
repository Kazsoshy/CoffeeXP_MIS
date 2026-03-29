using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Products;

[Authorize(Roles = "Admin")]
public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly IArchiveService _archiveService;

    public IndexModel(ApplicationDbContext context, IArchiveService archiveService)
    {
        _context = context;
        _archiveService = archiveService;
    }

    public IList<Product> Product { get; set; } = default!;
    public bool ShowDeactivated { get; set; }
    /// <summary>When viewing archived: ProductId -> true if can be permanently deleted (no sales).</summary>
    public Dictionary<int, bool> CanPermanentDelete { get; set; } = new();

    public async Task OnGetAsync(bool showDeactivated = false)
    {
        ShowDeactivated = showDeactivated;
        IQueryable<Product> query = showDeactivated
            ? _context.Products.IgnoreQueryFilters().Where(p => !p.IsActive).Include(p => p.Category)
            : _context.Products.Include(p => p.Category);
        Product = await query.OrderBy(p => p.ProductName).ToListAsync();

        if (showDeactivated && Product.Count > 0)
        {
            var ids = Product.Select(p => p.ProductId).ToList();
            var withSales = await _context.SaleDetails
                .Where(sd => ids.Contains(sd.ProductId))
                .Select(sd => sd.ProductId)
                .Distinct()
                .ToListAsync();
            CanPermanentDelete = ids.ToDictionary(id => id, id => !withSales.Contains(id));
        }
    }

    public async Task<IActionResult> OnPostRestoreAsync(int id)
    {
        try
        {
            await _archiveService.RestoreProductAsync(id);
            TempData["ProductMessage"] = "Product restored.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ProductError"] = ex.Message;
        }
        return RedirectToPage(new { showDeactivated = true });
    }

    public async Task<IActionResult> OnPostPermanentDeleteAsync(int id)
    {
        try
        {
            await _archiveService.PermanentlyDeleteProductAsync(id);
            TempData["ProductMessage"] = "Product permanently deleted.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ProductError"] = ex.Message;
        }
        return RedirectToPage(new { showDeactivated = true });
    }
}
