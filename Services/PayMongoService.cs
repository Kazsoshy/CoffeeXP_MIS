using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using CoffeeXP_MIS.Data;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Services;

public sealed class PayMongoService : IPayMongoService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly IServiceProvider _services;
    private readonly ILogger<PayMongoService> _logger;

    public PayMongoService(IHttpClientFactory httpClientFactory, IConfiguration configuration, IServiceProvider services, ILogger<PayMongoService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _services = services;
        _logger = logger;
    }

    public async Task<PayMongoCreateResult> CreatePaymentIntentAsync(decimal amountPhp, int businessId, int planId, string successUrl, string cancelUrl, string? planDisplayName = null)
    {
        var secretKey = _configuration["PayMongo:SecretKey"];
        if (string.IsNullOrEmpty(secretKey))
            return new PayMongoCreateResult(false, null, null, "PayMongo is not configured. Set PayMongo:SecretKey in appsettings.");

        var amountCentavos = (long)(amountPhp * 100);
        if (amountCentavos < 100) amountCentavos = 100;

        var displayDescription = !string.IsNullOrWhiteSpace(planDisplayName)
            ? $"CoffeeXP {planDisplayName} plan"
            : $"Subscription - Business {businessId}, Plan {planId}";

        // Use Checkout Session API to get a hosted checkout_url (Payment Intents only return client_key).
        var payload = new
        {
            data = new
            {
                attributes = new
                {
                    line_items = new[]
                    {
                        new
                        {
                            amount = amountCentavos,
                            currency = "PHP",
                            name = "CoffeeXP Subscription",
                            quantity = 1,
                            description = displayDescription
                        }
                    },
                    payment_method_types = new[] { "card", "gcash", "paymaya", "grab_pay", "shopee_pay", "billease", "dob", "qrph" },
                    success_url = successUrl,
                    cancel_url = cancelUrl,
                    description = displayDescription,
                    statement_descriptor = "CoffeeXP Subscription",
                    metadata = new Dictionary<string, string>
                    {
                        ["business_id"] = businessId.ToString(),
                        ["plan_id"] = planId.ToString()
                    }
                }
            }
        };

        var client = _httpClientFactory.CreateClient();
        client.BaseAddress = new Uri("https://api.paymongo.com/v1/");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes(secretKey + ":")));

        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        try
        {
            var response = await client.PostAsync("checkout_sessions", content);
            var body = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                return new PayMongoCreateResult(false, null, null, $"PayMongo error: {body}");

            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            var attrs = root.TryGetProperty("data", out var data) && data.TryGetProperty("attributes", out var attrsObj)
                ? attrsObj
                : default;
            if (attrs.ValueKind == JsonValueKind.Undefined)
                return new PayMongoCreateResult(false, null, null, "Invalid PayMongo response.");

            var checkoutUrl = attrs.TryGetProperty("checkout_url", out var urlEl) ? urlEl.GetString() : null;
            var clientKey = attrs.TryGetProperty("client_key", out var ck) ? ck.GetString() : null;
            return new PayMongoCreateResult(true, checkoutUrl, clientKey, null);
        }
        catch (Exception ex)
        {
            return new PayMongoCreateResult(false, null, null, ex.Message);
        }
    }

    public async Task<bool> HandleWebhookAsync(string payload, string signature)
    {
        var webhookSecret = _configuration["PayMongo:WebhookSecret"];
        if (string.IsNullOrEmpty(webhookSecret))
            return false;

        // PayMongo payment.paid payload: data.attributes.data = payment resource, data.attributes.data.attributes = payment fields
        using var doc = JsonDocument.Parse(payload);
        var root = doc.RootElement;
        if (!root.TryGetProperty("data", out var eventData)) return false;
        if (!eventData.TryGetProperty("attributes", out var eventAttrs)) return false;
        if (!eventAttrs.TryGetProperty("data", out var paymentData)) return false;
        if (!paymentData.TryGetProperty("attributes", out var attrs)) return false;

        var status = attrs.TryGetProperty("status", out var s) ? s.GetString() : null;
        if (status != "paid" && status != "succeeded") return false;

        var metadata = attrs.TryGetProperty("metadata", out var meta) ? meta : default;
        if (metadata.ValueKind == JsonValueKind.Undefined)
        {
            var payId = paymentData.TryGetProperty("id", out var pid) ? pid.GetString() : null;
            _logger.LogWarning("PayMongo webhook: payment has no metadata. PaymentId={PaymentId}. Check that checkout session metadata is forwarded.", payId);
            return false;
        }

        int businessId;
        int planId;
        if (metadata.TryGetProperty("business_id", out var bidEl) && metadata.TryGetProperty("plan_id", out var pidEl) &&
            int.TryParse(bidEl.GetString(), out businessId) && int.TryParse(pidEl.GetString(), out planId))
        {
            // Use metadata from payment (or payment intent when forwarded).
        }
        else
        {
            // Checkout Session may put metadata on the payment intent; fetch it.
            var piId = attrs.TryGetProperty("payment_intent_id", out var piEl) ? piEl.GetString() : null;
            if (string.IsNullOrEmpty(piId))
            {
                var keys = metadata.ValueKind == JsonValueKind.Object ? string.Join(", ", metadata.EnumerateObject().Select(p => p.Name)) : metadata.ValueKind.ToString();
                _logger.LogWarning("PayMongo webhook: payment metadata missing business_id/plan_id and no payment_intent_id. Metadata keys: {Keys}", keys);
                return false;
            }
            var (bid, pid) = await GetPaymentIntentMetadataAsync(piId);
            if (!bid.HasValue || !pid.HasValue)
            {
                _logger.LogWarning("PayMongo webhook: could not get business_id/plan_id from payment intent {PaymentIntentId}.", piId);
                return false;
            }
            businessId = bid.Value;
            planId = pid.Value;
        }

        var paymentId = paymentData.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;

        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var subSvc = scope.ServiceProvider.GetRequiredService<ISubscriptionService>();

        await subSvc.ActivateSubscriptionAsync(businessId, planId, "paymongo", paymentId ?? "webhook");

        var payment = new Models.Payment
        {
            BusinessId = businessId,
            Amount = attrs.TryGetProperty("amount", out var amt) ? amt.GetDecimal() / 100 : 0,
            Status = "completed",
            PaymentMethod = "paymongo",
            Reference = paymentId,
            PaidAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };
        db.Payments.Add(payment);
        await db.SaveChangesAsync();

        return true;
    }

    /// <summary>Fetch payment intent from PayMongo and return business_id and plan_id from metadata (used when payment object has no metadata).</summary>
    private async Task<(int? BusinessId, int? PlanId)> GetPaymentIntentMetadataAsync(string paymentIntentId)
    {
        var secretKey = _configuration["PayMongo:SecretKey"];
        if (string.IsNullOrEmpty(secretKey)) return (null, null);

        var client = _httpClientFactory.CreateClient();
        client.BaseAddress = new Uri("https://api.paymongo.com/v1/");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes(secretKey + ":")));

        try
        {
            var response = await client.GetAsync($"payment_intents/{paymentIntentId}");
            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode) return (null, null);

            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("data", out var data) || !data.TryGetProperty("attributes", out var attrs))
                return (null, null);
            if (!attrs.TryGetProperty("metadata", out var meta)) return (null, null);
            if (!meta.TryGetProperty("business_id", out var bidEl) || !meta.TryGetProperty("plan_id", out var pidEl))
                return (null, null);
            if (!int.TryParse(bidEl.GetString(), out var bid) || !int.TryParse(pidEl.GetString(), out var pid))
                return (null, null);
            return (bid, pid);
        }
        catch
        {
            return (null, null);
        }
    }
}
