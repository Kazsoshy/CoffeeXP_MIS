# Inventory business logic — equivalent SQL (reference)

The application uses **InventoryService** (C#) for all inventory movements. Below are equivalent SQL patterns for the same rules.

---

## 1. Stock OUT (on sale)

When a sale is created, for each product line we deduct ingredients and log.

```sql
-- 1) Get required deduction per inventory item for a sale (example: product 1 qty 2, product 2 qty 1)
SELECT pi.InventoryItemId, ii.ItemName, SUM(pi.QuantityRequired * @qty) AS Required
FROM Product_Ingredients pi
INNER JOIN Inventory_Items ii ON ii.InventoryItemId = pi.InventoryItemId
WHERE pi.ProductId IN (1, 2)  -- and corresponding quantities from sale lines
GROUP BY pi.InventoryItemId, ii.ItemName;

-- 2) Validate: ensure no current_stock goes negative (run before deducting)
SELECT ii.InventoryItemId, ii.ItemName, ii.CurrentStock, req.TotalRequired
FROM Inventory_Items ii
INNER JOIN (SELECT InventoryItemId, SUM(QuantityRequired * Qty) AS TotalRequired FROM ...) req ON req.InventoryItemId = ii.InventoryItemId
WHERE ii.CurrentStock < req.TotalRequired;
-- If any row returned → insufficient stock, abort.

-- 3) Deduct and log (inside a transaction)
BEGIN TRANSACTION;

UPDATE Inventory_Items SET CurrentStock = CurrentStock - @deduct WHERE InventoryItemId = @id;
INSERT INTO Inventory_Logs (InventoryItemId, UserId, ChangeType, Quantity, LogDate)
VALUES (@id, @userId, 'STOCK_OUT', -@deduct, GETUTCDATE());

COMMIT;
```

---

## 2. Stock IN (restock)

```sql
BEGIN TRANSACTION;

UPDATE Inventory_Items SET CurrentStock = CurrentStock + @quantity WHERE InventoryItemId = @id;
INSERT INTO Inventory_Logs (InventoryItemId, UserId, ChangeType, Quantity, LogDate)
VALUES (@id, @userId, 'STOCK_IN', @quantity, GETUTCDATE());

COMMIT;
```

---

## 3. Low stock check

Items below reorder level are considered low stock (used in UI and reports).

```sql
SELECT * FROM Inventory_Items WHERE CurrentStock <= ReorderLevel;
```

---

## 4. Available quantity for a product

Maximum units that can be sold based on limiting ingredient.

```sql
SELECT MIN(FLOOR(ii.CurrentStock / pi.QuantityRequired)) AS Available
FROM Product_Ingredients pi
INNER JOIN Inventory_Items ii ON ii.InventoryItemId = pi.InventoryItemId
WHERE pi.ProductId = @productId AND pi.QuantityRequired > 0;
```
