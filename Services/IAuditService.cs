namespace CoffeeXP_MIS.Services;

public interface IAuditService
{
    Task LogAsync(string userId, string action, CancellationToken cancellationToken = default);
}
