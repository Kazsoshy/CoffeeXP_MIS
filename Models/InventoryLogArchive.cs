namespace CoffeeXP_MIS.Models;

/// <summary>
/// Archive table for Inventory_Logs older than retention period.
/// </summary>
public sealed class InventoryLogArchive
{
    public int ArchiveLogId { get; set; }
    public int BusinessId { get; set; }
    public int InventoryLogId { get; set; }
    public int InventoryItemId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string ChangeType { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public DateTime LogDate { get; set; }
    public DateTime ArchivedAt { get; set; }
}
