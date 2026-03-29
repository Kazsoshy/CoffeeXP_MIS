namespace CoffeeXP_MIS.Models;

/// <summary>
/// Archive table for Sales older than retention period.
/// </summary>
public sealed class SaleArchive
{
    public int ArchiveId { get; set; }
    public int BusinessId { get; set; }
    public int SaleId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public DateTime SaleDate { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime ArchivedAt { get; set; }
}
