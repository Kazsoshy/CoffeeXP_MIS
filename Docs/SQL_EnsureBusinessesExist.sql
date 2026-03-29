-- =============================================================================
-- Fix: "FK_Products_Businesses_BusinessId" when creating product as different Admin
-- Your Admin is assigned to a BusinessId that has no row in Businesses.
-- Run this to create missing business rows (no sample data).
-- =============================================================================

-- Ensure Business 1 exists (often created by migration)
IF NOT EXISTS (SELECT 1 FROM Businesses WHERE BusinessId = 1)
BEGIN
    SET IDENTITY_INSERT Businesses ON;
    INSERT INTO Businesses (BusinessId, BusinessName, SubscriptionStatus, CreatedAt)
    VALUES (1, N'Default Business', N'Active', GETUTCDATE());
    SET IDENTITY_INSERT Businesses OFF;
END

-- Ensure Business 2 exists (needed if you have a second Admin/Business)
IF NOT EXISTS (SELECT 1 FROM Businesses WHERE BusinessId = 2)
BEGIN
    SET IDENTITY_INSERT Businesses ON;
    INSERT INTO Businesses (BusinessId, BusinessName, SubscriptionStatus, CreatedAt)
    VALUES (2, N'Coffee Shop Two', N'Active', GETUTCDATE());
    SET IDENTITY_INSERT Businesses OFF;
END

-- Add more if your Admins use BusinessId 3, 4, etc.
-- IF NOT EXISTS (SELECT 1 FROM Businesses WHERE BusinessId = 3)
-- BEGIN
--     SET IDENTITY_INSERT Businesses ON;
--     INSERT INTO Businesses (BusinessId, BusinessName, SubscriptionStatus, CreatedAt)
--     VALUES (3, N'Coffee Shop Three', N'Active', GETUTCDATE());
--     SET IDENTITY_INSERT Businesses OFF;
-- END

SELECT BusinessId, BusinessName, SubscriptionStatus FROM Businesses ORDER BY BusinessId;
