namespace CoffeeXP_MIS.Services;

/// <summary>
/// Archives old financial and inventory records to archive tables. Uses transactions.
/// </summary>
public interface IArchiveJobService
{
    /// <summary>
    /// Copies Sales and Sale_Details older than retention years to archive tables. Does not delete (financial records policy).
    /// Uses a single transaction.
    /// </summary>
    Task<ArchiveResult> ArchiveOldSalesAsync(int retentionYears = 3, CancellationToken ct = default);

    /// <summary>
    /// Copies Inventory_Logs older than retention years to archive table. Does not delete (financial records policy).
    /// Uses a single transaction.
    /// </summary>
    Task<ArchiveResult> ArchiveOldInventoryLogsAsync(int retentionYears = 3, CancellationToken ct = default);
}

public record ArchiveResult(int SalesArchived, int SaleDetailsArchived, int InventoryLogsArchived, bool Success, string? ErrorMessage);
