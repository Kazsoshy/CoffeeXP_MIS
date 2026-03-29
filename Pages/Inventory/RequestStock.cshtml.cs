using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Pages.Inventory;

[Authorize(Roles = "Barista")]
public class RequestStockModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public RequestStockModel(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public List<InventoryItem> InventoryItems { get; set; } = new();
    public SelectList InventoryItemSelectList { get; set; } = null!;

    [BindProperty]
    public RequestInput Input { get; set; } = new();

    public class RequestInput
    {
        [Required]
        [Display(Name = "Inventory item")]
        public int InventoryItemId { get; set; }

        [Required]
        [Range(1, 100000)]
        [Display(Name = "Quantity requested")]
        public int QuantityRequested { get; set; }

        [MaxLength(500)]
        [Display(Name = "Notes (optional)")]
        public string? Notes { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(int? inventoryItemId = null)
    {
        await LoadItemsAsync();
        if (inventoryItemId.HasValue)
            Input.InventoryItemId = inventoryItemId.Value;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadItemsAsync();
        if (!ModelState.IsValid)
            return Page();

        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            ModelState.AddModelError(string.Empty, "User not found.");
            return Page();
        }

        var item = await _context.InventoryItems.FindAsync(Input.InventoryItemId);
        if (item == null)
        {
            ModelState.AddModelError(string.Empty, "Inventory item not found.");
            return Page();
        }

        _context.StockRequests.Add(new StockRequest
        {
            InventoryItemId = Input.InventoryItemId,
            RequestedByUserId = userId,
            QuantityRequested = Input.QuantityRequested,
            Notes = Input.Notes,
            RequestedAt = DateTime.UtcNow,
            Status = "Pending"
        });
        await _context.SaveChangesAsync();

        TempData["RequestStockMessage"] = $"Request submitted for {item.ItemName} ({Input.QuantityRequested} {item.Unit}). A manager will review it.";
        return RedirectToPage("MyStockRequests");
    }

    private async Task LoadItemsAsync()
    {
        InventoryItems = await _context.InventoryItems.OrderBy(i => i.ItemName).ToListAsync();
        InventoryItemSelectList = new SelectList(InventoryItems, "InventoryItemId", "ItemName");
    }
}
