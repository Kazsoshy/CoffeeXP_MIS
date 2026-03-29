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
public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IInventoryService _inventoryService;

    public IndexModel(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IInventoryService inventoryService)
    {
        _context = context;
        _userManager = userManager;
        _inventoryService = inventoryService;
    }

        public IList<SaleRowViewModel> Sale { get; set; } = default!;

        public class SaleRowViewModel
        {
            public int SaleId { get; set; }
            public DateTime SaleDate { get; set; }
            public decimal TotalAmount { get; set; }
            public string SoldByEmail { get; set; } = string.Empty;
            public string Status { get; set; } = "Completed";
            public string? VoidReason { get; set; }
            public DateTime? VoidedAt { get; set; }
            public string? VoidedByEmail { get; set; }
        }

        public async Task OnGetAsync()
        {
            var query = _context.Sales.AsQueryable();

            if (User.IsInRole("Barista") && !User.IsInRole("Manager") && !User.IsInRole("Admin") && !User.IsInRole("Accountant"))
            {
                var currentUserId = _userManager.GetUserId(User);
                query = query.Where(s => s.UserId == currentUserId);
            }

            var sales = await query
                .OrderByDescending(s => s.SaleDate)
                .Select(s => new { s.SaleId, s.SaleDate, s.TotalAmount, s.UserId, s.Status, s.VoidReason, s.VoidedAt, s.VoidedByUserId })
                .ToListAsync();

            var userIds = sales.Select(s => s.UserId).Concat(sales.Where(s => s.VoidedByUserId != null).Select(s => s.VoidedByUserId!)).Distinct().ToList();
            var userMap = new Dictionary<string, string>();
            foreach (var uid in userIds)
            {
                var user = await _userManager.FindByIdAsync(uid);
                userMap[uid] = user?.Email ?? uid;
            }

            Sale = sales.Select(s => new SaleRowViewModel
            {
                SaleId = s.SaleId,
                SaleDate = s.SaleDate,
                TotalAmount = s.TotalAmount,
                SoldByEmail = userMap.GetValueOrDefault(s.UserId, s.UserId),
                Status = s.Status ?? "Completed",
                VoidReason = s.VoidReason,
                VoidedAt = s.VoidedAt,
                VoidedByEmail = s.VoidedByUserId != null ? userMap.GetValueOrDefault(s.VoidedByUserId, s.VoidedByUserId) : null
            }).ToList();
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
                return RedirectToPage();
            }

            var sale = await _context.Sales.FirstOrDefaultAsync(s => s.SaleId == id);
            if (sale == null) {
                if (isAjax) return new JsonResult(new { success = false, message = "Sale not found." }) { StatusCode = 404 };
                TempData["SaleError"] = "Sale not found."; return RedirectToPage();
            }
            if (sale.Status == "Voided") {
                if (isAjax) return new JsonResult(new { success = false, message = "Sale is already voided." }) { StatusCode = 400 };
                TempData["SaleError"] = "Sale is already voided."; return RedirectToPage();
            }

            var currentUserId = _userManager.GetUserId(User);

            if (isBarista && !canVoidAnyTime)
            {
                if (sale.UserId != currentUserId)
                {
                    if (isAjax) return new JsonResult(new { success = false, message = "You can only void your own sales." }) { StatusCode = 403 };
                    TempData["SaleError"] = "You can only void your own sales.";
                    return RedirectToPage();
                }

                var minutesSinceSale = (DateTime.UtcNow - sale.SaleDate).TotalMinutes;
                if (minutesSinceSale > 10)
                {
                    if (isAjax) return new JsonResult(new { success = false, message = "Baristas can only void a sale within 10 minutes. Ask a Manager or Admin." }) { StatusCode = 403 };
                    TempData["SaleError"] = "Baristas can only void a sale within 10 minutes. Ask a Manager or Admin.";
                    return RedirectToPage();
                }
            }

            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) {
                if (isAjax) return new JsonResult(new { success = false, message = "User not found." }) { StatusCode = 400 };
                TempData["SaleError"] = "User not found."; return RedirectToPage();
            }
            reason = (reason ?? "").Trim();
            if (string.IsNullOrEmpty(reason)) {
                if (isAjax) return new JsonResult(new { success = false, message = "Reason is required to void a sale." }) { StatusCode = 400 };
                TempData["SaleError"] = "Reason is required to void a sale."; return RedirectToPage();
            }

            sale.Status = "Voided";
            sale.VoidedByUserId = userId;
            sale.VoidReason = reason.Length > 500 ? reason.Substring(0, 500) : reason;
            sale.VoidedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            await _inventoryService.ProcessStockReversalForSaleAsync(id, userId);

            if (isAjax)
                return new JsonResult(new { success = true, voidReason = sale.VoidReason });
            TempData["SaleMessage"] = "Sale voided. Inventory has been reversed.";
            return RedirectToPage();
        }
}
