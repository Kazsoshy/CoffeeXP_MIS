using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Services;

public sealed class AuditService : IAuditService
{
    private readonly ApplicationDbContext _context;

    public AuditService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task LogAsync(string userId, string action, CancellationToken cancellationToken = default)
    {
        var entry = new AuditLog
        {
            UserId = userId,
            Action = action.Length > 250 ? action[..250] : action,
            LogDate = DateTime.UtcNow
        };
        _context.AuditLogs.Add(entry);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
