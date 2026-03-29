using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;

namespace CoffeeXP_MIS.Pages.Inventory;

[Authorize(Roles = "Manager,Admin")]
public class RestockModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly IInventoryService _inventoryService;
    private readonly UserManager<ApplicationUser> _userManager;

    public RestockModel(ApplicationDbContext context, IInventoryService inventoryService, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _inventoryService = inventoryService;
        _userManager = userManager;
    }

    public IList<InventoryItem> InventoryItems { get; set; } = new List<InventoryItem>();

    [BindProperty]
    public RestockInput Input { get; set; } = new();

    public class RestockInput
    {
        [Required]
        [Display(Name = "Inventory item")]
        public int InventoryItemId { get; set; }

        [Required]
        [Range(1, 10000)]
        [Display(Name = "Quantity to add")]
        public int Quantity { get; set; }

        [MaxLength(200)]
        [Display(Name = "Notes (optional)")]
        public string? Notes { get; set; }
    }

    public async Task OnGetAsync()
    {
        await LoadItemsAsync();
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

        try
        {
            await _inventoryService.ProcessStockInAsync(Input.InventoryItemId, Input.Quantity, userId);
            var item = InventoryItems.FirstOrDefault(i => i.InventoryItemId == Input.InventoryItemId);
            TempData["RestockMessage"] = $"Restocked {item?.ItemName ?? "item"}: +{Input.Quantity} units.";
            return RedirectToPage();
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return Page();
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return Page();
        }
    }

    private async Task LoadItemsAsync()
    {
        InventoryItems = await _context.InventoryItems
            .OrderBy(i => i.ItemName)
            .ToListAsync();
    }
}
