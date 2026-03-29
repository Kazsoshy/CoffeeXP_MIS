-- Run this after the migration failed at the last step (adding FK on Inventory_Logs).
-- 1. Clear old inventory logs (they referenced Products; we now reference Inventory_Items).
-- 2. Add the FK that the migration could not add due to invalid data.

USE [CoffeeXP]; -- adjust database name if different

-- Remove rows so InventoryItemId can reference Inventory_Items
DELETE FROM [dbo].[Inventory_Logs];

-- Add the foreign key (same as the migration's last step)
IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = N'FK_Inventory_Logs_Inventory_Items_InventoryItemId'
)
BEGIN
    ALTER TABLE [dbo].[Inventory_Logs]
    ADD CONSTRAINT [FK_Inventory_Logs_Inventory_Items_InventoryItemId]
    FOREIGN KEY ([InventoryItemId]) REFERENCES [dbo].[Inventory_Items] ([InventoryItemId]) ON DELETE NO ACTION;
END

-- Mark the migration as applied so EF doesn't try to run it again
IF NOT EXISTS (SELECT 1 FROM [dbo].[__EFMigrationsHistory] WHERE [MigrationId] = N'20260301190555_RefactorToInventoryItemsAndExpenses')
BEGIN
    INSERT INTO [dbo].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260301190555_RefactorToInventoryItemsAndExpenses', N'8.0.23');
END
