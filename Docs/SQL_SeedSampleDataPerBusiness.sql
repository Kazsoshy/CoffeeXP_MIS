-- =============================================================================
-- Seed sample data per business (multi-tenant)
-- Run this after multi-tenant migration. Creates 2 businesses and sample
-- categories, products, and inventory items for each so Admins see isolated data.
-- =============================================================================

SET NOCOUNT ON;

-- 1) Ensure two businesses exist
IF NOT EXISTS (SELECT 1 FROM Businesses WHERE BusinessId = 1)
BEGIN
    SET IDENTITY_INSERT Businesses ON;
    INSERT INTO Businesses (BusinessId, BusinessName, SubscriptionStatus, CreatedAt)
    VALUES (1, N'Coffee Shop One', N'Active', GETUTCDATE());
    SET IDENTITY_INSERT Businesses OFF;
END
ELSE
    UPDATE Businesses SET BusinessName = N'Coffee Shop One', SubscriptionStatus = N'Active' WHERE BusinessId = 1;

IF NOT EXISTS (SELECT 1 FROM Businesses WHERE BusinessId = 2)
BEGIN
    SET IDENTITY_INSERT Businesses ON;
    INSERT INTO Businesses (BusinessId, BusinessName, SubscriptionStatus, CreatedAt)
    VALUES (2, N'Coffee Shop Two', N'Active', GETUTCDATE());
    SET IDENTITY_INSERT Businesses OFF;
END
ELSE
    UPDATE Businesses SET BusinessName = N'Coffee Shop Two', SubscriptionStatus = N'Active' WHERE BusinessId = 2;

-- 2) Variables to hold inserted IDs
DECLARE @Cat1_Bev INT, @Cat1_Food INT, @Cat2_Bev INT, @Cat2_Food INT;
DECLARE @Prod1_A INT, @Prod1_B INT, @Prod1_C INT, @Prod2_A INT, @Prod2_B INT, @Prod2_C INT;
DECLARE @Inv1_A INT, @Inv1_B INT, @Inv2_A INT, @Inv2_B INT;

-- ========== BUSINESS 1 ==========
-- Categories
INSERT INTO Categories (BusinessId, CategoryName, IsActive, DeletedAt) VALUES (1, N'Beverages', 1, NULL);
SET @Cat1_Bev = SCOPE_IDENTITY();
INSERT INTO Categories (BusinessId, CategoryName, IsActive, DeletedAt) VALUES (1, N'Food', 1, NULL);
SET @Cat1_Food = SCOPE_IDENTITY();

-- Products
INSERT INTO Products (BusinessId, ProductName, Price, CategoryId, IsActive, DeletedAt) VALUES (1, N'Espresso', 80.00, @Cat1_Bev, 1, NULL);
SET @Prod1_A = SCOPE_IDENTITY();
INSERT INTO Products (BusinessId, ProductName, Price, CategoryId, IsActive, DeletedAt) VALUES (1, N'Latte', 120.00, @Cat1_Bev, 1, NULL);
SET @Prod1_B = SCOPE_IDENTITY();
INSERT INTO Products (BusinessId, ProductName, Price, CategoryId, IsActive, DeletedAt) VALUES (1, N'Croissant', 65.00, @Cat1_Food, 1, NULL);
SET @Prod1_C = SCOPE_IDENTITY();

-- Inventory items
INSERT INTO Inventory_Items (BusinessId, ItemName, Unit, CurrentStock, ReorderLevel, UnitCost) VALUES (1, N'Coffee Beans', N'kg', 50, 10, 450.00);
SET @Inv1_A = SCOPE_IDENTITY();
INSERT INTO Inventory_Items (BusinessId, ItemName, Unit, CurrentStock, ReorderLevel, UnitCost) VALUES (1, N'Fresh Milk', N'L', 20, 5, 85.00);
SET @Inv1_B = SCOPE_IDENTITY();

-- Product ingredients (optional: link product to ingredient)
INSERT INTO Product_Ingredients (ProductId, InventoryItemId, QuantityRequired) VALUES (@Prod1_A, @Inv1_A, 0.02);  -- Espresso uses beans
INSERT INTO Product_Ingredients (ProductId, InventoryItemId, QuantityRequired) VALUES (@Prod1_B, @Inv1_A, 0.025);
INSERT INTO Product_Ingredients (ProductId, InventoryItemId, QuantityRequired) VALUES (@Prod1_B, @Inv1_B, 0.2);   -- Latte uses milk

-- ========== BUSINESS 2 ==========
-- Categories
INSERT INTO Categories (BusinessId, CategoryName, IsActive, DeletedAt) VALUES (2, N'Beverages', 1, NULL);
SET @Cat2_Bev = SCOPE_IDENTITY();
INSERT INTO Categories (BusinessId, CategoryName, IsActive, DeletedAt) VALUES (2, N'Food', 1, NULL);
SET @Cat2_Food = SCOPE_IDENTITY();

-- Products
INSERT INTO Products (BusinessId, ProductName, Price, CategoryId, IsActive, DeletedAt) VALUES (2, N'Americano', 90.00, @Cat2_Bev, 1, NULL);
SET @Prod2_A = SCOPE_IDENTITY();
INSERT INTO Products (BusinessId, ProductName, Price, CategoryId, IsActive, DeletedAt) VALUES (2, N'Cappuccino', 110.00, @Cat2_Bev, 1, NULL);
SET @Prod2_B = SCOPE_IDENTITY();
INSERT INTO Products (BusinessId, ProductName, Price, CategoryId, IsActive, DeletedAt) VALUES (2, N'Panini', 95.00, @Cat2_Food, 1, NULL);
SET @Prod2_C = SCOPE_IDENTITY();

-- Inventory items
INSERT INTO Inventory_Items (BusinessId, ItemName, Unit, CurrentStock, ReorderLevel, UnitCost) VALUES (2, N'Coffee Beans', N'kg', 30, 8, 460.00);
SET @Inv2_A = SCOPE_IDENTITY();
INSERT INTO Inventory_Items (BusinessId, ItemName, Unit, CurrentStock, ReorderLevel, UnitCost) VALUES (2, N'Oat Milk', N'L', 15, 5, 120.00);
SET @Inv2_B = SCOPE_IDENTITY();

INSERT INTO Product_Ingredients (ProductId, InventoryItemId, QuantityRequired) VALUES (@Prod2_A, @Inv2_A, 0.025);
INSERT INTO Product_Ingredients (ProductId, InventoryItemId, QuantityRequired) VALUES (@Prod2_B, @Inv2_A, 0.02);
INSERT INTO Product_Ingredients (ProductId, InventoryItemId, QuantityRequired) VALUES (@Prod2_B, @Inv2_B, 0.18);

-- 3) Verify
SELECT N'Businesses' AS [Table], BusinessId, BusinessName, SubscriptionStatus FROM Businesses ORDER BY BusinessId;
SELECT N'Categories' AS [Table], CategoryId, BusinessId, CategoryName FROM Categories ORDER BY BusinessId, CategoryId;
SELECT N'Products' AS [Table], ProductId, BusinessId, ProductName, Price, CategoryId FROM Products ORDER BY BusinessId, ProductId;
SELECT N'Inventory_Items' AS [Table], InventoryItemId, BusinessId, ItemName, Unit, CurrentStock FROM Inventory_Items ORDER BY BusinessId, InventoryItemId;

PRINT N'Done. Assign Admins to BusinessId 1 or 2 in AspNetUsers; then log in as each Admin to see only that business''s data.';
