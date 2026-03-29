using System.ComponentModel.DataAnnotations;

namespace CoffeeXP_MIS.Models;

/// <summary>
/// SaaS subscription plan (e.g. Starter, Pro, Enterprise).
/// </summary>
public sealed class Plan
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public decimal Price { get; set; }

    /// <summary>monthly, yearly</summary>
    [Required, MaxLength(20)]
    public string BillingCycle { get; set; } = "monthly";

    public int MaxUsers { get; set; } = 10;

    /// <summary>JSON array of feature strings</summary>
    public string? Features { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();
}
