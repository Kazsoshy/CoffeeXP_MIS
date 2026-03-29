using System.ComponentModel.DataAnnotations;

namespace CoffeeXP_MIS.Models;

/// <summary>
/// Payment record for a subscription charge.
/// </summary>
public sealed class Payment
{
    public int Id { get; set; }

    public int BusinessId { get; set; }
    public Business Business { get; set; } = null!;

    public int? SubscriptionId { get; set; }
    public Subscription? Subscription { get; set; }

    public decimal Amount { get; set; }

    /// <summary>pending, completed, failed, refunded</summary>
    [Required, MaxLength(20)]
    public string Status { get; set; } = "pending";

    [MaxLength(50)]
    public string? PaymentMethod { get; set; }

    [MaxLength(200)]
    public string? Reference { get; set; }

    public DateTime? PaidAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
