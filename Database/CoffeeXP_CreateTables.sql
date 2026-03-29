/*
  CoffeeXP MIS - Core tables (per provided ERD)
  Target: Microsoft SQL Server

  Notes:
  - This script creates Roles/Users/etc. as per the ERD you provided.
  - Your project already includes ASP.NET Identity tables (AspNetUsers/AspNetRoles).
    If you want to reuse Identity instead of a custom Users/Roles table, tell me and I’ll adapt the schema.
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    /* 1) Lookup tables */
    IF OBJECT_ID(N'dbo.Roles', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Roles
        (
            role_id   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
            role_name NVARCHAR(100)     NOT NULL
        );

        CREATE UNIQUE INDEX UX_Roles_role_name ON dbo.Roles(role_name);
    END;

    IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Categories
        (
            category_id   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
            category_name NVARCHAR(150)     NOT NULL
        );

        CREATE UNIQUE INDEX UX_Categories_category_name ON dbo.Categories(category_name);
    END;

    /* 2) Principal entities */
    IF OBJECT_ID(N'dbo.[Users]', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.[Users]
        (
            user_id    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
            first_name NVARCHAR(100)     NOT NULL,
            last_name  NVARCHAR(100)     NOT NULL,
            email      NVARCHAR(256)     NOT NULL,
            [password] NVARCHAR(255)     NOT NULL, -- store a hash, not plaintext
            [status]   NVARCHAR(50)      NOT NULL,
            role_id    INT               NOT NULL
        );

        CREATE UNIQUE INDEX UX_Users_email ON dbo.[Users](email);
        CREATE INDEX IX_Users_role_id ON dbo.[Users](role_id);
    END;

    IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Products
        (
            product_id     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Products PRIMARY KEY,
            product_name   NVARCHAR(200)     NOT NULL,
            price          DECIMAL(18,2)     NOT NULL,
            cost           DECIMAL(18,2)     NOT NULL,
            stock_quantity INT               NOT NULL CONSTRAINT DF_Products_stock_quantity DEFAULT (0),
            category_id    INT               NOT NULL
        );

        CREATE INDEX IX_Products_category_id ON dbo.Products(category_id);
        CREATE INDEX IX_Products_product_name ON dbo.Products(product_name);
    END;

    /* 3) Transactional entities */
    IF OBJECT_ID(N'dbo.Sales', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Sales
        (
            sale_id       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Sales PRIMARY KEY,
            user_id       INT               NOT NULL,
            sale_date     DATETIME2(0)      NOT NULL CONSTRAINT DF_Sales_sale_date DEFAULT (SYSUTCDATETIME()),
            total_amount  DECIMAL(18,2)     NOT NULL
        );

        CREATE INDEX IX_Sales_user_id ON dbo.Sales(user_id);
        CREATE INDEX IX_Sales_sale_date ON dbo.Sales(sale_date);
    END;

    IF OBJECT_ID(N'dbo.Sale_Details', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Sale_Details
        (
            sale_detail_id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Sale_Details PRIMARY KEY,
            sale_id        INT               NOT NULL,
            product_id     INT               NOT NULL,
            quantity       INT               NOT NULL,
            subtotal       DECIMAL(18,2)     NOT NULL
        );

        CREATE INDEX IX_Sale_Details_sale_id ON dbo.Sale_Details(sale_id);
        CREATE INDEX IX_Sale_Details_product_id ON dbo.Sale_Details(product_id);
        CREATE UNIQUE INDEX UX_Sale_Details_sale_product ON dbo.Sale_Details(sale_id, product_id);
    END;

    IF OBJECT_ID(N'dbo.Inventory_Logs', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Inventory_Logs
        (
            inventory_log_id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Inventory_Logs PRIMARY KEY,
            product_id       INT               NOT NULL,
            user_id          INT               NOT NULL,
            change_type      NVARCHAR(50)      NOT NULL,
            quantity         INT               NOT NULL,
            log_date         DATETIME2(0)      NOT NULL CONSTRAINT DF_Inventory_Logs_log_date DEFAULT (SYSUTCDATETIME())
        );

        CREATE INDEX IX_Inventory_Logs_product_id ON dbo.Inventory_Logs(product_id);
        CREATE INDEX IX_Inventory_Logs_user_id ON dbo.Inventory_Logs(user_id);
        CREATE INDEX IX_Inventory_Logs_log_date ON dbo.Inventory_Logs(log_date);
    END;

    IF OBJECT_ID(N'dbo.Budgets', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Budgets
        (
            budget_id        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Budgets PRIMARY KEY,
            period_type      NVARCHAR(50)      NOT NULL,
            start_date       DATE              NOT NULL,
            end_date         DATE              NOT NULL,
            projected_sales  DECIMAL(18,2)     NOT NULL,
            projected_cost   DECIMAL(18,2)     NOT NULL,
            created_by       INT               NOT NULL
        );

        CREATE INDEX IX_Budgets_created_by ON dbo.Budgets(created_by);
        CREATE INDEX IX_Budgets_period ON dbo.Budgets(start_date, end_date);
    END;

    IF OBJECT_ID(N'dbo.Audit_Logs', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Audit_Logs
        (
            audit_id  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Audit_Logs PRIMARY KEY,
            user_id   INT               NOT NULL,
            [action]  NVARCHAR(250)     NOT NULL,
            log_date  DATETIME2(0)      NOT NULL CONSTRAINT DF_Audit_Logs_log_date DEFAULT (SYSUTCDATETIME())
        );

        CREATE INDEX IX_Audit_Logs_user_id ON dbo.Audit_Logs(user_id);
        CREATE INDEX IX_Audit_Logs_log_date ON dbo.Audit_Logs(log_date);
    END;

    /* 4) Foreign keys (added after all tables exist) */
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Users_Roles_role_id')
        ALTER TABLE dbo.[Users]
        ADD CONSTRAINT FK_Users_Roles_role_id
            FOREIGN KEY (role_id) REFERENCES dbo.Roles(role_id)
            ON DELETE NO ACTION ON UPDATE NO ACTION;

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Products_Categories_category_id')
        ALTER TABLE dbo.Products
        ADD CONSTRAINT FK_Products_Categories_category_id
            FOREIGN KEY (category_id) REFERENCES dbo.Categories(category_id)
            ON DELETE NO ACTION ON UPDATE NO ACTION;

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Sales_Users_user_id')
        ALTER TABLE dbo.Sales
        ADD CONSTRAINT FK_Sales_Users_user_id
            FOREIGN KEY (user_id) REFERENCES dbo.[Users](user_id)
            ON DELETE NO ACTION ON UPDATE NO ACTION;

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Sale_Details_Sales_sale_id')
        ALTER TABLE dbo.Sale_Details
        ADD CONSTRAINT FK_Sale_Details_Sales_sale_id
            FOREIGN KEY (sale_id) REFERENCES dbo.Sales(sale_id)
            ON DELETE CASCADE ON UPDATE NO ACTION;

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Sale_Details_Products_product_id')
        ALTER TABLE dbo.Sale_Details
        ADD CONSTRAINT FK_Sale_Details_Products_product_id
            FOREIGN KEY (product_id) REFERENCES dbo.Products(product_id)
            ON DELETE NO ACTION ON UPDATE NO ACTION;

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Inventory_Logs_Products_product_id')
        ALTER TABLE dbo.Inventory_Logs
        ADD CONSTRAINT FK_Inventory_Logs_Products_product_id
            FOREIGN KEY (product_id) REFERENCES dbo.Products(product_id)
            ON DELETE NO ACTION ON UPDATE NO ACTION;

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Inventory_Logs_Users_user_id')
        ALTER TABLE dbo.Inventory_Logs
        ADD CONSTRAINT FK_Inventory_Logs_Users_user_id
            FOREIGN KEY (user_id) REFERENCES dbo.[Users](user_id)
            ON DELETE NO ACTION ON UPDATE NO ACTION;

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Budgets_Users_created_by')
        ALTER TABLE dbo.Budgets
        ADD CONSTRAINT FK_Budgets_Users_created_by
            FOREIGN KEY (created_by) REFERENCES dbo.[Users](user_id)
            ON DELETE NO ACTION ON UPDATE NO ACTION;

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Audit_Logs_Users_user_id')
        ALTER TABLE dbo.Audit_Logs
        ADD CONSTRAINT FK_Audit_Logs_Users_user_id
            FOREIGN KEY (user_id) REFERENCES dbo.[Users](user_id)
            ON DELETE NO ACTION ON UPDATE NO ACTION;

    /* 5) Basic sanity checks */
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Products_price_nonnegative')
        ALTER TABLE dbo.Products
        ADD CONSTRAINT CK_Products_price_nonnegative CHECK (price >= 0 AND cost >= 0 AND stock_quantity >= 0);

    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Sale_Details_quantity_positive')
        ALTER TABLE dbo.Sale_Details
        ADD CONSTRAINT CK_Sale_Details_quantity_positive CHECK (quantity > 0 AND subtotal >= 0);

    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Sales_total_amount_nonnegative')
        ALTER TABLE dbo.Sales
        ADD CONSTRAINT CK_Sales_total_amount_nonnegative CHECK (total_amount >= 0);

    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Budgets_date_range')
        ALTER TABLE dbo.Budgets
        ADD CONSTRAINT CK_Budgets_date_range CHECK (start_date <= end_date AND projected_sales >= 0 AND projected_cost >= 0);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

