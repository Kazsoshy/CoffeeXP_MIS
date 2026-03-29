using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Sales;

[Authorize(Roles = "Barista,Manager,Admin,Accountant")]
public class DetailsModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IInventoryService _inventoryService;

    public DetailsModel(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IInventoryService inventoryService)
    {
        _context = context;
        _userManager = userManager;
        _inventoryService = inventoryService;
    }

    public Sale Sale { get; set; } = default!;
    public string SoldByEmail { get; set; } = string.Empty;
    public string? VoidedByEmail { get; set; }

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id == null) return NotFound();

        var sale = await _context.Sales.Include(s => s.SaleDetails).ThenInclude(sd => sd.Product).FirstOrDefaultAsync(m => m.SaleId == id);
        if (sale == null) return NotFound();

        Sale = sale;
        var user = await _userManager.FindByIdAsync(sale.UserId);
        SoldByEmail = user?.Email ?? sale.UserId;
        if (sale.VoidedByUserId != null)
        {
            var voidedBy = await _userManager.FindByIdAsync(sale.VoidedByUserId);
            VoidedByEmail = voidedBy?.Email ?? sale.VoidedByUserId;
        }
        return Page();
    }

    public async Task<IActionResult> OnPostVoidAsync(int id, string reason)
    {
        var isAjax = string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

        bool canVoidAnyTime = User.IsInRole("Admin") || User.IsInRole("Manager");
        bool isBarista = User.IsInRole("Barista");
        if (!canVoidAnyTime && !isBarista)
        {
            if (isAjax) return new JsonResult(new { success = false, message = "You do not have permission to void sales." }) { StatusCode = 403 };
            TempData["SaleError"] = "You do not have permission to void sales.";
            return RedirectToPage(new { id });
        }

        var sale = await _context.Sales.FirstOrDefaultAsync(s => s.SaleId == id);
        if (sale == null) {
            if (isAjax) return new JsonResult(new { success = false, message = "Sale not found." }) { StatusCode = 404 };
            TempData["SaleError"] = "Sale not found."; return RedirectToPage("./Index");
        }
        if (sale.Status == "Voided") {
            if (isAjax) return new JsonResult(new { success = false, message = "Sale is already voided." }) { StatusCode = 400 };
            TempData["SaleError"] = "Sale is already voided."; return RedirectToPage(new { id });
        }

        if (isBarista && !canVoidAnyTime)
        {
            var minutesSinceSale = (DateTime.UtcNow - sale.SaleDate).TotalMinutes;
            if (minutesSinceSale > 10)
            {
                if (isAjax) return new JsonResult(new { success = false, message = "Baristas can only void a sale within 10 minutes. Ask a Manager or Admin." }) { StatusCode = 403 };
                TempData["SaleError"] = "Baristas can only void a sale within 10 minutes. Ask a Manager or Admin.";
                return RedirectToPage(new { id });
            }
        }

        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) {
            if (isAjax) return new JsonResult(new { success = false, message = "User not found." }) { StatusCode = 400 };
            TempData["SaleError"] = "User not found."; return RedirectToPage(new { id });
        }
        reason = (reason ?? "").Trim();
        if (string.IsNullOrEmpty(reason)) {
            if (isAjax) return new JsonResult(new { success = false, message = "Reason is required to void a sale." }) { StatusCode = 400 };
            TempData["SaleError"] = "Reason is required to void a sale."; return RedirectToPage(new { id });
        }

        sale.Status = "Voided";
        sale.VoidedByUserId = userId;
        sale.VoidReason = reason.Length > 500 ? reason.Substring(0, 500) : reason;
        sale.VoidedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        await _inventoryService.ProcessStockReversalForSaleAsync(id, userId);

        if (isAjax)
            return new JsonResult(new { success = true });
        TempData["SaleMessage"] = "Sale voided. Inventory has been reversed.";
        return RedirectToPage(new { id });
    }
}
