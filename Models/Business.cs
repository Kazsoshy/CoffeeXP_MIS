using System.ComponentModel.DataAnnotations;

namespace CoffeeXP_MIS.Models;

/// <summary>
/// Represents a coffee shop / company (tenant) in the SaaS platform.
/// </summary>
public sealed class Business
{
    public int BusinessId { get; set; }

    [Required, MaxLength(200)]
    public string BusinessName { get; set; } = string.Empty;

    [MaxLength(256)]
    public string? Email { get; set; }

    /// <summary>active, suspended</summary>
    [MaxLength(50)]
    public string Status { get; set; } = "active";

    /// <summary>Legacy; prefer Subscription.Status. active, trial, suspended, cancelled</summary>
    [MaxLength(50)]
    public string SubscriptionStatus { get; set; } = "Active";

    /// <summary>14-day free trial ends at. Null if no trial or trial ended.</summary>
    public DateTime? TrialEndsAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ApplicationUser> Users { get; set; } = new List<ApplicationUser>();
    public ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
