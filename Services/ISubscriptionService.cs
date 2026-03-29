namespace CoffeeXP_MIS.Services;

public interface ISubscriptionService
{
    /// <summary>True if the business has an active or trial subscription that hasn't expired.</summary>
    Task<bool> IsSubscriptionActiveAsync(int businessId);

    /// <summary>Get current subscription for the business.</summary>
    Task<SubscriptionStatusDto?> GetSubscriptionStatusAsync(int businessId);

    /// <summary>Create trial subscription when Super Admin creates a company.</summary>
    Task CreateTrialSubscriptionAsync(int businessId);

    /// <summary>Activate paid subscription after successful payment.</summary>
    Task ActivateSubscriptionAsync(int businessId, int planId, string paymentProvider, string paymentReference);
}

public record SubscriptionStatusDto(
    string Status,
    DateTime? TrialEndsAt,
    DateTime? SubscriptionEndsAt,
    string? PlanName,
    decimal? PlanPrice,
    bool IsActive);
