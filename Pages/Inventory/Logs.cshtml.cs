using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;

namespace CoffeeXP_MIS.Pages.Inventory;

[Authorize(Roles = "Manager,Admin")]
public class LogsModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public LogsModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public IList<InventoryLogEntry> Logs { get; set; } = new List<InventoryLogEntry>();

    public class InventoryLogEntry
    {
        public int InventoryLogId { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public string ChangeType { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public DateTime LogDate { get; set; }
        public string UserEmail { get; set; } = "—";
    }

    public async Task OnGetAsync()
    {
        var logs = await _context.InventoryLogs
            .Include(l => l.InventoryItem)
            .OrderByDescending(l => l.LogDate)
            .Take(200)
            .ToListAsync();

        var userIds = logs.Select(l => l.UserId).Distinct().ToList();
        var users = await _context.Users
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Email ?? u.UserName ?? "—");

        Logs = logs.Select(l => new InventoryLogEntry
        {
            InventoryLogId = l.InventoryLogId,
            ItemName = l.InventoryItem?.ItemName ?? "—",
            ChangeType = l.ChangeType,
            Quantity = l.Quantity,
            LogDate = l.LogDate,
            UserEmail = users.GetValueOrDefault(l.UserId, "—")
        }).ToList();
    }
}
