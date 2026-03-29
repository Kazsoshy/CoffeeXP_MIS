using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Pages.Admin;

[Authorize(Roles = "SuperAdmin,Admin")]
public class ViewArchiveModel : PageModel
{
    private readonly ApplicationDbContext _db;

    public ViewArchiveModel(ApplicationDbContext db)
    {
        _db = db;
    }

    public IList<SaleArchive> SalesArchive { get; set; } = new List<SaleArchive>();
    public IList<InventoryLogArchive> InventoryLogsArchive { get; set; } = new List<InventoryLogArchive>();
    public int SalesArchiveCount { get; set; }
    public int InventoryLogsArchiveCount { get; set; }

    public async Task OnGetAsync(int? salesTop = 100, int? logsTop = 100)
    {
        var takeSales = Math.Min(salesTop ?? 100, 500);
        var takeLogs = Math.Min(logsTop ?? 100, 500);

        SalesArchiveCount = await _db.SalesArchive.CountAsync();
        InventoryLogsArchiveCount = await _db.InventoryLogsArchive.CountAsync();

        SalesArchive = await _db.SalesArchive
            .OrderByDescending(s => s.ArchivedAt)
            .Take(takeSales)
            .ToListAsync();

        InventoryLogsArchive = await _db.InventoryLogsArchive
            .OrderByDescending(l => l.ArchivedAt)
            .Take(takeLogs)
            .ToListAsync();
    }
}
