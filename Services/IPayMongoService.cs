namespace CoffeeXP_MIS.Services;

public interface IPayMongoService
{
    /// <summary>Create a PayMongo checkout session. Returns checkout URL for hosted payment page.</summary>
    Task<PayMongoCreateResult> CreatePaymentIntentAsync(decimal amountPhp, int businessId, int planId, string successUrl, string cancelUrl, string? planDisplayName = null);

    /// <summary>Verify and process webhook from PayMongo. Returns true if subscription was activated.</summary>
    Task<bool> HandleWebhookAsync(string payload, string signature);
}

public record PayMongoCreateResult(bool Success, string? CheckoutUrl, string? ClientKey, string? Error);
