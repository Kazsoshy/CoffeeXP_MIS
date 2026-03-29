using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;

namespace CoffeeXP_MIS.Pages.Manager;

[Authorize(Roles = "Manager,Admin")]
public class ApproveStockRequestsModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly IInventoryService _inventoryService;
    private readonly UserManager<ApplicationUser> _userManager;

    public ApproveStockRequestsModel(
        ApplicationDbContext context,
        IInventoryService inventoryService,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _inventoryService = inventoryService;
        _userManager = userManager;
    }

    public IList<StockRequest> PendingRequests { get; set; } = new List<StockRequest>();
    public IList<StockRequest> RecentRequests { get; set; } = new List<StockRequest>();

    public async Task OnGetAsync()
    {
        var now = DateTime.UtcNow;
        PendingRequests = await _context.StockRequests
            .Where(sr => sr.Status == "Pending")
            .Include(sr => sr.InventoryItem)
            .OrderBy(sr => sr.RequestedAt)
            .ToListAsync();

        RecentRequests = await _context.StockRequests
            .Where(sr => sr.Status != "Pending")
            .Include(sr => sr.InventoryItem)
            .OrderByDescending(sr => sr.ReviewedAt ?? sr.RequestedAt)
            .Take(20)
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostApproveAsync(int id)
    {
        var request = await _context.StockRequests
            .Include(sr => sr.InventoryItem)
            .FirstOrDefaultAsync(sr => sr.StockRequestId == id);
        if (request == null || request.Status != "Pending")
            return NotFound();

        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return RedirectToPage();

        try
        {
            await _inventoryService.ProcessStockInAsync(request.InventoryItemId, request.QuantityRequested, userId);
        }
        catch (Exception)
        {
            TempData["ApproveError"] = "Failed to add stock. Please try again.";
            return RedirectToPage();
        }

        request.Status = "Approved";
        request.ReviewedByUserId = userId;
        request.ReviewedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        TempData["ApproveMessage"] = $"Approved: {request.InventoryItem?.ItemName} +{request.QuantityRequested}. Stock has been added.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRejectAsync(int id, string? reviewNotes = null)
    {
        var request = await _context.StockRequests
            .Include(sr => sr.InventoryItem)
            .FirstOrDefaultAsync(sr => sr.StockRequestId == id);
        if (request == null || request.Status != "Pending")
            return NotFound();

        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return RedirectToPage();

        request.Status = "Rejected";
        request.ReviewedByUserId = userId;
        request.ReviewedAt = DateTime.UtcNow;
        request.ReviewNotes = reviewNotes?.Trim().Length > 0 ? reviewNotes?.Trim() : null;
        await _context.SaveChangesAsync();

        TempData["ApproveMessage"] = $"Rejected request for {request.InventoryItem?.ItemName}.";
        return RedirectToPage();
    }
}
