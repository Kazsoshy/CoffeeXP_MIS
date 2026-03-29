using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CoffeeXP_MIS.Pages.Admin;

[Authorize(Roles = "SuperAdmin,Admin")]
public class ArchiveJobModel : PageModel
{
    private readonly IArchiveJobService _archiveJob;
    private readonly ILogger<ArchiveJobModel> _logger;

    public ArchiveJobModel(IArchiveJobService archiveJob, ILogger<ArchiveJobModel> logger)
    {
        _archiveJob = archiveJob;
        _logger = logger;
    }

    public ArchiveResult? LastResult { get; set; }

    public Task OnGetAsync() => Task.CompletedTask;

    public async Task<IActionResult> OnPostArchiveSalesAsync(int retentionYears = 3)
    {
        var result = await _archiveJob.ArchiveOldSalesAsync(retentionYears);
        LastResult = result;
        TempData["ArchiveMessage"] = result.Success
            ? $"Archived {result.SalesArchived} sales, {result.SaleDetailsArchived} sale details."
            : $"Archive failed: {result.ErrorMessage}";
        if (!result.Success)
            _logger.LogWarning("Archive sales failed: {Error}", result.ErrorMessage);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostArchiveInventoryLogsAsync(int retentionYears = 3)
    {
        var result = await _archiveJob.ArchiveOldInventoryLogsAsync(retentionYears);
        LastResult = result;
        TempData["ArchiveMessage"] = result.Success
            ? $"Archived {result.InventoryLogsArchived} inventory logs."
            : $"Archive failed: {result.ErrorMessage}";
        if (!result.Success)
            _logger.LogWarning("Archive inventory logs failed: {Error}", result.ErrorMessage);
        return RedirectToPage();
    }
}
