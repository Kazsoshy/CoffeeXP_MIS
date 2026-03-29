-- Backfill Payment records from existing paid Subscriptions so Super Admin sees monthly revenue and payment history.
-- Run once if you had activations (success-redirect or webhook) that didn't create a Payment row.

INSERT INTO Payments (BusinessId, SubscriptionId, Amount, Status, PaymentMethod, Reference, PaidAt, CreatedAt)
SELECT
    s.BusinessId,
    s.Id,
    p.Price,
    N'completed',
    COALESCE(s.PaymentProvider, N'paymongo'),
    COALESCE(s.PaymentReference, N'backfill'),
    s.StartedAt,
    s.StartedAt
FROM Subscriptions s
INNER JOIN Plans p ON p.Id = s.PlanId
WHERE s.Status = N'active'
  AND p.Name <> N'Free Trial'
  AND NOT EXISTS (
      SELECT 1 FROM Payments pm
      WHERE pm.BusinessId = s.BusinessId
        AND pm.SubscriptionId = s.Id
  );

-- Verify: check Payments and monthly totals
-- SELECT * FROM Payments ORDER BY PaidAt DESC;
-- SELECT SUM(Amount) AS MonthlyRevenue FROM Payments WHERE Status = N'completed' AND PaidAt >= DATEFROMPARTS(YEAR(GETUTCDATE()), MONTH(GETUTCDATE()), 1);
