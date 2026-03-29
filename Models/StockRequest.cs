using System.ComponentModel.DataAnnotations;

namespace CoffeeXP_MIS.Models;

/// <summary>
/// Restock request submitted by Barista when inventory is low. Manager/Admin approves or rejects.
/// </summary>
public sealed class StockRequest
{
    public int StockRequestId { get; set; }
    public int BusinessId { get; set; }
    public Business? Business { get; set; }

    public int InventoryItemId { get; set; }
    public InventoryItem? InventoryItem { get; set; }

    [Required, MaxLength(450)]
    public string RequestedByUserId { get; set; } = string.Empty;

    [Range(1, 100000)]
    public int QuantityRequested { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    public DateTime RequestedAt { get; set; }

    /// <summary>Pending, Approved, Rejected</summary>
    [Required, MaxLength(20)]
    public string Status { get; set; } = "Pending";

    [MaxLength(450)]
    public string? ReviewedByUserId { get; set; }

    public DateTime? ReviewedAt { get; set; }

    [MaxLength(500)]
    public string? ReviewNotes { get; set; }
}
