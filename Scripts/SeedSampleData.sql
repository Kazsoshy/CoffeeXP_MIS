-- =============================================
-- CoffeeXP MIS - Sample data for SSMS
-- Run this against your CoffeeXP database.
-- Users/roles are NOT created here (use the app or Identity).
-- =============================================

-- Use the SAME database as in appsettings.json "DefaultConnection" (e.g. Database=db41215)
USE CoffeeXP;
GO

-- Skip if you already have categories (optional: delete existing to re-seed)
IF EXISTS (SELECT 1 FROM Categories)
BEGIN
    PRINT 'Categories already exist. Skipping seed. Delete Categories/Products/Sales etc. to re-run.';
    RETURN;
END

-- 1. Categories
INSERT INTO Categories (CategoryName) VALUES
    (N'Hot Coffee'),
    (N'Cold Beverages'),
    (N'Pastries'),
    (N'Add-ons');
GO

-- 2. Products (reference categories by name)
INSERT INTO Products (ProductName, CategoryId, Price, Cost, StockQuantity)
SELECT N'Espresso',      CategoryId,  80,  25, 100 FROM Categories WHERE CategoryName = N'Hot Coffee'
UNION ALL SELECT N'Americano',   CategoryId,  95,  28, 100 FROM Categories WHERE CategoryName = N'Hot Coffee'
UNION ALL SELECT N'Latte',       CategoryId, 120,  35,  80 FROM Categories WHERE CategoryName = N'Hot Coffee'
UNION ALL SELECT N'Cappuccino',  CategoryId, 125,  38,  80 FROM Categories WHERE CategoryName = N'Hot Coffee'
UNION ALL SELECT N'Mocha',       CategoryId, 135,  42,  60 FROM Categories WHERE CategoryName = N'Hot Coffee'
UNION ALL SELECT N'Iced Coffee', CategoryId, 100,  30,  70 FROM Categories WHERE CategoryName = N'Cold Beverages'
UNION ALL SELECT N'Iced Latte',  CategoryId, 130,  38,  70 FROM Categories WHERE CategoryName = N'Cold Beverages'
UNION ALL SELECT N'Cold Brew',   CategoryId, 110,  28,  50 FROM Categories WHERE CategoryName = N'Cold Beverages'
UNION ALL SELECT N'Croissant',   CategoryId,  85,  35,  25 FROM Categories WHERE CategoryName = N'Pastries'
UNION ALL SELECT N'Chocolate Cake', CategoryId, 120, 50, 15 FROM Categories WHERE CategoryName = N'Pastries'
UNION ALL SELECT N'Extra Shot',  CategoryId,  25,   8, 200 FROM Categories WHERE CategoryName = N'Add-ons'
UNION ALL SELECT N'Oat Milk',    CategoryId,  30,  12,  40 FROM Categories WHERE CategoryName = N'Add-ons';
GO

-- 3. Sales + Sale_Details + Inventory_Logs (only if you have at least one user in AspNetUsers)
DECLARE @UserId NVARCHAR(450) = (SELECT TOP 1 Id FROM AspNetUsers);

IF @UserId IS NOT NULL
BEGIN
    DECLARE @SaleId INT, @ProductId INT, @Qty INT, @Subtotal DECIMAL(18,2), @SaleDate DATETIME2(0);
    DECLARE @i INT = 0, @d INT = 0;
    DECLARE @Products TABLE (ProductId INT, Price DECIMAL(18,2), RowNum INT);
    INSERT INTO @Products (ProductId, Price, RowNum)
    SELECT ProductId, Price, ROW_NUMBER() OVER (ORDER BY ProductId) FROM Products;

    -- ~30 days of sample sales (a few per day)
    WHILE @d < 30
    BEGIN
        SET @SaleDate = DATEADD(DAY, -@d, CAST(GETUTCDATE() AS DATE));
        SET @SaleDate = DATEADD(HOUR, 8 + (@d % 10), @SaleDate);
        SET @i = 0;
        WHILE @i < 5
        BEGIN
            SELECT TOP 1 @ProductId = ProductId, @Subtotal = Price FROM @Products ORDER BY NEWID();
            SET @Qty = 1 + (ABS(CHECKSUM(NEWID())) % 3);
            SET @Subtotal = @Subtotal * @Qty;

            INSERT INTO Sales (UserId, SaleDate, TotalAmount) VALUES (@UserId, DATEADD(MINUTE, @i * 15, @SaleDate), @Subtotal);
            SET @SaleId = SCOPE_IDENTITY();

            INSERT INTO Sale_Details (SaleId, ProductId, Quantity, Subtotal) VALUES (@SaleId, @ProductId, @Qty, @Subtotal);
            -- Optional: log as seed (stock not decremented so numbers stay visible)
            INSERT INTO Inventory_Logs (ProductId, UserId, ChangeType, Quantity, LogDate) VALUES (@ProductId, @UserId, N'Seed', -@Qty, DATEADD(MINUTE, @i * 15, @SaleDate));

            SET @i = @i + 1;
        END
        SET @d = @d + 1;
    END

    -- One budget for current month
    INSERT INTO Budgets (PeriodType, StartDate, EndDate, ProjectedSales, ProjectedCost, CreatedByUserId)
    SELECT N'Monthly',
           DATEFROMPARTS(YEAR(GETUTCDATE()), MONTH(GETUTCDATE()), 1),
           EOMONTH(GETUTCDATE()),
           85000,
           32000,
           @UserId
    WHERE NOT EXISTS (SELECT 1 FROM Budgets b WHERE b.PeriodType = N'Monthly' AND b.StartDate = DATEFROMPARTS(YEAR(GETUTCDATE()), MONTH(GETUTCDATE()), 1));

    PRINT 'Sales, Sale_Details, Inventory_Logs, and Budget seeded.';
END
ELSE
    PRINT 'No user in AspNetUsers. Skipping Sales/Budgets. Create a user in the app first, then run again or add Sales manually.';

PRINT 'Done. Categories and Products seeded.';
GO
