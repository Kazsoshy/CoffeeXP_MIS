using System.ComponentModel.DataAnnotations;

namespace CoffeeXP_MIS.Models;

public sealed class Sale
{
    public int SaleId { get; set; }
    public int BusinessId { get; set; }
    public Business? Business { get; set; }

    public string UserId { get; set; } = string.Empty;

    public DateTime SaleDate { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "Total amount must be 0 or greater.")]
    public decimal TotalAmount { get; set; }

    /// <summary>Completed or Voided</summary>
    [MaxLength(20)]
    public string Status { get; set; } = "Completed";

    [MaxLength(450)]
    public string? VoidedByUserId { get; set; }

    [MaxLength(500)]
    public string? VoidReason { get; set; }

    public DateTime? VoidedAt { get; set; }

    public ICollection<SaleDetail> SaleDetails { get; set; } = new List<SaleDetail>();
}

