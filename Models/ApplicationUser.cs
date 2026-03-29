using Microsoft.AspNetCore.Identity;

namespace CoffeeXP_MIS.Models;

/// <summary>
/// Extended Identity user with soft-delete and multi-tenant support.
/// Super Admin has BusinessId = null; all other roles belong to one business.
/// IdentityUser already provides: Email, UserName, PhoneNumber.
/// </summary>
public sealed class ApplicationUser : IdentityUser
{
    [System.ComponentModel.DataAnnotations.MaxLength(100)]
    public string? FirstName { get; set; }

    [System.ComponentModel.DataAnnotations.MaxLength(100)]
    public string? LastName { get; set; }

    /// <summary>Null for Super Admin (platform); required for Admin, Manager, Barista, Accountant.</summary>
    public int? BusinessId { get; set; }
    public Business? Business { get; set; }

    /// <summary>Default true. Set to false when user is "deleted" (deactivated).</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Set when user is deactivated. Null for active users.</summary>
    public DateTime? DeletedAt { get; set; }

    /// <summary>Display name: "FirstName LastName" or Email if names missing.</summary>
    public string DisplayName => string.IsNullOrWhiteSpace(FirstName) && string.IsNullOrWhiteSpace(LastName)
        ? (Email ?? UserName ?? "—")
        : $"{FirstName?.Trim() ?? ""} {LastName?.Trim() ?? ""}".Trim();
}
