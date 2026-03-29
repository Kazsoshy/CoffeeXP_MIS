-- =============================================================================
-- Link admin@gmail.com to all existing data (single-tenant / default business)
-- Run this after multi-tenant migration so admin@gmail.com is the Admin for
-- BusinessId = 1 and all data stays in that business.
-- =============================================================================

-- 1) Ensure a business exists (migration usually inserts BusinessId = 1)
IF NOT EXISTS (SELECT 1 FROM Businesses WHERE BusinessId = 1)
BEGIN
    SET IDENTITY_INSERT Businesses ON;
    INSERT INTO Businesses (BusinessId, BusinessName, SubscriptionStatus, CreatedAt)
    VALUES (1, N'Default Business', N'Active', GETUTCDATE());
    SET IDENTITY_INSERT Businesses OFF;
END

-- 2) Set admin@gmail.com to belong to BusinessId = 1 (so they see all data for that business)
UPDATE AspNetUsers
SET BusinessId = 1
WHERE Email = N'admin@gmail.com';

-- 3) Ensure all operational data is tied to BusinessId = 1 (in case any rows have 0 or NULL)
--    (Migration should have added columns with default 1; this is a safety backfill.)

UPDATE Categories   SET BusinessId = 1 WHERE BusinessId IS NULL OR BusinessId = 0;
UPDATE Products     SET BusinessId = 1 WHERE BusinessId IS NULL OR BusinessId = 0;
UPDATE Inventory_Items SET BusinessId = 1 WHERE BusinessId IS NULL OR BusinessId = 0;
UPDATE Sales        SET BusinessId = 1 WHERE BusinessId IS NULL OR BusinessId = 0;
UPDATE Expenses     SET BusinessId = 1 WHERE BusinessId IS NULL OR BusinessId = 0;
UPDATE Budgets      SET BusinessId = 1 WHERE BusinessId IS NULL OR BusinessId = 0;
UPDATE Stock_Requests SET BusinessId = 1 WHERE BusinessId IS NULL OR BusinessId = 0;
UPDATE Inventory_Logs SET BusinessId = 1 WHERE BusinessId IS NULL OR BusinessId = 0;
UPDATE Sales_Archive SET BusinessId = 1 WHERE BusinessId IS NULL OR BusinessId = 0;
UPDATE Sale_Details_Archive SET BusinessId = 1 WHERE BusinessId IS NULL OR BusinessId = 0;
UPDATE Inventory_Logs_Archive SET BusinessId = 1 WHERE BusinessId IS NULL OR BusinessId = 0;

-- Audit_Logs: optional (BusinessId is nullable). Uncomment to assign existing logs to business 1:
-- UPDATE Audit_Logs SET BusinessId = 1 WHERE BusinessId IS NULL;

-- 4) Verify: admin user and row counts for business 1
SELECT N'admin user' AS [Check], Id, Email, BusinessId FROM AspNetUsers WHERE Email = N'admin@gmail.com';
SELECT N'Business 1' AS [Check], BusinessId, BusinessName FROM Businesses WHERE BusinessId = 1;
SELECT N'Categories' AS [Table], COUNT(*) AS Cnt FROM Categories WHERE BusinessId = 1;
SELECT N'Products' AS [Table], COUNT(*) AS Cnt FROM Products WHERE BusinessId = 1;
SELECT N'Sales' AS [Table], COUNT(*) AS Cnt FROM Sales WHERE BusinessId = 1;
