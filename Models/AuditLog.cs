namespace CoffeeXP_MIS.Models;

public sealed class AuditLog
{
    public int AuditId { get; set; }
    /// <summary>Null for platform (Super Admin) actions.</summary>
    public int? BusinessId { get; set; }
    public Business? Business { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;
    public DateTime LogDate { get; set; }
}

