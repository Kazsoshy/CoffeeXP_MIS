# SaaS Subscription System Setup

## Overview

- **Super Admin** creates companies (14-day free trial).
- **Company Admin** is assigned per company.
- When trial expires, Company Admin must subscribe via PayMongo to continue.

## Database

Run the migration:

```bash
dotnet ef database update
```

Tables: `Plans`, `Subscriptions`, `Payments`. Columns added to `Businesses`: `Email`, `Status`, `TrialEndsAt`.

## PayMongo Configuration

1. Sign up at [PayMongo](https://paymongo.com).
2. Get your **Secret Key** (starts with `sk_`) and **Webhook Secret**.
3. Add to `appsettings.Development.json` or User Secrets:

```json
{
  "PayMongo": {
    "SecretKey": "sk_test_xxx",
    "WebhookSecret": "whsec_xxx"
  }
}
```

## Webhook Setup

1. In PayMongo Dashboard, create a webhook.
2. URL: `https://yourdomain.com/api/paymongo/webhook`
3. Events: `payment.succeeded` (or equivalent for payment success).
4. Include `business_id` and `plan_id` in payment metadata when creating the payment intent.

## Flow

1. **Create company** (Super Admin) → 14-day trial starts, trial subscription created.
2. **Assign Admin** (Super Admin) → Admin logs in, sees trial status on Billing page.
3. **Trial expires** → Admin is redirected to Billing; must subscribe to continue.
4. **Subscribe** (Admin) → Chooses plan → PayMongo checkout → Webhook fires → Subscription activated.

## API Endpoints

- `GET /api/subscription/status` — Current subscription status (requires auth).
- `POST /api/paymongo/webhook` — PayMongo webhook (no auth).

## Default Plans (Seeded)

- Free Trial (₱0)
- Starter (₱499/mo)
- Pro (₱999/mo)
- Enterprise (₱1,999/mo)
