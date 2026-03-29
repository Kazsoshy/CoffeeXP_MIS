using System.ComponentModel.DataAnnotations;

namespace CoffeeXP_MIS.Models;

/// <summary>
/// Company subscription (trial, active, cancelled, expired).
/// </summary>
public sealed class Subscription
{
    public int Id { get; set; }

    public int BusinessId { get; set; }
    public Business Business { get; set; } = null!;

    public int PlanId { get; set; }
    public Plan Plan { get; set; } = null!;

    /// <summary>trial, active, cancelled, expired</summary>
    [Required, MaxLength(20)]
    public string Status { get; set; } = "trial";

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    /// <summary>When subscription period ends (renewal date or trial end).</summary>
    public DateTime? EndsAt { get; set; }

    [MaxLength(100)]
    public string? PaymentProvider { get; set; }

    [MaxLength(200)]
    public string? PaymentReference { get; set; }

    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
