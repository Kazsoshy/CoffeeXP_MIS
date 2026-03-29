namespace CoffeeXP_MIS.Services;

/// <summary>
/// Thrown when a delete is attempted on Sales, SaleDetails, InventoryLogs, Expenses, or AuditLogs.
/// </summary>
public sealed class FinancialRecordsGuardException : InvalidOperationException
{
    public FinancialRecordsGuardException()
        : base(ArchiveService.FinancialRecordsErrorMessage)
    {
    }
}
