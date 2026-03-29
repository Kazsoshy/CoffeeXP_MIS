using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Services;

public sealed class ArchiveJobService : IArchiveJobService
{
    private readonly ApplicationDbContext _db;

    public ArchiveJobService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<ArchiveResult> ArchiveOldSalesAsync(int retentionYears = 3, CancellationToken ct = default)
    {
        var cutoff = DateTime.UtcNow.AddYears(-retentionYears);
        int salesArchived = 0;
        int detailsArchived = 0;

        try
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(ct);

            var alreadyArchivedIds = await _db.SalesArchive.Select(a => a.SaleId).ToListAsync(ct);
            var oldSales = await _db.Sales
                .Where(s => s.SaleDate < cutoff && !alreadyArchivedIds.Contains(s.SaleId))
                .Include(s => s.SaleDetails)
                .ToListAsync(ct);

            foreach (var sale in oldSales)
            {
                foreach (var detail in sale.SaleDetails)
                {
                    _db.SaleDetailsArchive.Add(new SaleDetailArchive
                    {
                        BusinessId = sale.BusinessId,
                        SaleDetailId = detail.SaleDetailId,
                        SaleId = detail.SaleId,
                        ProductId = detail.ProductId,
                        Quantity = detail.Quantity,
                        Subtotal = detail.Subtotal,
                        ArchivedAt = DateTime.UtcNow
                    });
                    detailsArchived++;
                }
                _db.SalesArchive.Add(new SaleArchive
                {
                    BusinessId = sale.BusinessId,
                    SaleId = sale.SaleId,
                    UserId = sale.UserId,
                    SaleDate = sale.SaleDate,
                    TotalAmount = sale.TotalAmount,
                    ArchivedAt = DateTime.UtcNow
                });
                salesArchived++;
            }

            // Copy only — do not delete. Financial records cannot be deleted per policy.
            await _db.SaveChangesAsync(ct);

            await transaction.CommitAsync(ct);
            return new ArchiveResult(salesArchived, detailsArchived, 0, true, null);
        }
        catch (Exception ex)
        {
            return new ArchiveResult(salesArchived, detailsArchived, 0, false, ex.Message);
        }
    }

    public async Task<ArchiveResult> ArchiveOldInventoryLogsAsync(int retentionYears = 3, CancellationToken ct = default)
    {
        var cutoff = DateTime.UtcNow.AddYears(-retentionYears);
        int logsArchived = 0;

        try
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(ct);

            var alreadyArchivedLogIds = await _db.InventoryLogsArchive.Select(a => a.InventoryLogId).ToListAsync(ct);
            var oldLogs = await _db.InventoryLogs
                .Where(l => l.LogDate < cutoff && !alreadyArchivedLogIds.Contains(l.InventoryLogId))
                .ToListAsync(ct);

            foreach (var log in oldLogs)
            {
                _db.InventoryLogsArchive.Add(new InventoryLogArchive
                {
                    BusinessId = log.BusinessId,
                    InventoryLogId = log.InventoryLogId,
                    InventoryItemId = log.InventoryItemId,
                    UserId = log.UserId,
                    ChangeType = log.ChangeType,
                    Quantity = log.Quantity,
                    LogDate = log.LogDate,
                    ArchivedAt = DateTime.UtcNow
                });
                logsArchived++;
            }

            // Copy only — do not delete. Inventory_Logs cannot be deleted per policy.
            await _db.SaveChangesAsync(ct);

            await transaction.CommitAsync(ct);
            return new ArchiveResult(0, 0, logsArchived, true, null);
        }
        catch (Exception ex)
        {
            return new ArchiveResult(0, 0, logsArchived, false, ex.Message);
        }
    }
}
