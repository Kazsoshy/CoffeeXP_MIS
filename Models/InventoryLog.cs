namespace CoffeeXP_MIS.Models;

/// <summary>
/// Inventory_Logs: tracks changes to an inventory item (Inventory_Items). user_id references AspNetUsers.Id.
/// </summary>
public sealed class InventoryLog
{
    public int InventoryLogId { get; set; }
    public int BusinessId { get; set; }
    public Business? Business { get; set; }

    public int InventoryItemId { get; set; }
    public InventoryItem? InventoryItem { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string ChangeType { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public DateTime LogDate { get; set; }
}
