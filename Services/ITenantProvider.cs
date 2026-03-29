namespace CoffeeXP_MIS.Services;

/// <summary>
/// Provides the current tenant (business) context for the request.
/// Super Admin has null; Admin/Manager/Barista/Accountant have their business id.
/// Used by ApplicationDbContext global query filters for data isolation.
/// </summary>
public interface ITenantProvider
{
    /// <summary>Current user's BusinessId, or null for Super Admin (platform-wide access).</summary>
    int? CurrentBusinessId { get; }
}
