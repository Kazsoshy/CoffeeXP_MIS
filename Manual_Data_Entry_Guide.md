# Manual Data Entry Guide

Same data that was previously auto-seeded. Enter in this order in the app.

---

## 1. Categories

Add these 4 categories (e.g. **Categories → Create**):

| Category Name   |
|----------------|
| Hot Coffee     |
| Cold Beverages |
| Pastries       |
| Add-ons        |

---

## 2. Products

Add these products (**Products → Create**). Use the category you created in step 1.

| Product Name    | Category        | Price |
|-----------------|-----------------|-------|
| Espresso        | Hot Coffee      | 80    |
| Americano       | Hot Coffee      | 95    |
| Latte           | Hot Coffee      | 120   |
| Cappuccino      | Hot Coffee      | 125   |
| Mocha           | Hot Coffee      | 135   |
| Iced Coffee     | Cold Beverages  | 100   |
| Iced Latte      | Cold Beverages  | 130   |
| Cold Brew       | Cold Beverages  | 110   |
| Croissant       | Pastries        | 85    |
| Chocolate Cake  | Pastries        | 120   |
| Extra Shot      | Add-ons         | 25    |
| Oat Milk        | Add-ons         | 30    |

---

## 3. Inventory Items (raw ingredients)

Add these at **Inventory Items → Create**:

| Item Name       | Unit | Current Stock | Reorder Level | Unit Cost |
|-----------------|------|---------------|---------------|-----------|
| Milk            | L    | 50            | 10            | 80        |
| Coffee Beans    | kg   | 20            | 5             | 450       |
| Sugar           | kg   | 15            | 3             | 60        |
| Chocolate Syrup | L    | 10            | 2             | 120       |
| Oat Milk        | L    | 20            | 5             | 95        |
| Espresso Shot   | shot | 500           | 100           | 8         |

---

## 4. Product Ingredients (recipes)

For each product below, go to **Products → [product] → Ingredients** and add the listed ingredients with the given **Quantity required**.

### Latte
| Inventory Item | Quantity Required |
|----------------|-------------------|
| Milk           | 0.2               |
| Espresso Shot  | 1                 |

### Cappuccino
| Inventory Item | Quantity Required |
|----------------|-------------------|
| Milk           | 0.25              |
| Espresso Shot  | 1                 |

### Mocha
| Inventory Item | Quantity Required |
|----------------|-------------------|
| Milk           | 0.2               |
| Espresso Shot  | 1                 |
| Chocolate Syrup| 0.03              |

### Americano
| Inventory Item | Quantity Required |
|----------------|-------------------|
| Espresso Shot  | 2                 |

### Espresso
| Inventory Item | Quantity Required |
|----------------|-------------------|
| Espresso Shot  | 1                 |

### Iced Latte
| Inventory Item | Quantity Required |
|----------------|-------------------|
| Milk           | 0.2               |
| Espresso Shot  | 1                 |

### Oat Milk (product)
| Inventory Item | Quantity Required |
|----------------|-------------------|
| Oat Milk       | 0.1               |

### Extra Shot (product)
| Inventory Item | Quantity Required |
|----------------|-------------------|
| Espresso Shot  | 1                 |

*(Products with no ingredients listed — Iced Coffee, Cold Brew, Croissant, Chocolate Cake — can be left without ingredients; the system will allow up to 999 quantity for sale.)*

---

## 5. Budget (optional)

If you use **Budgets**, add one for the current month:

- **Period type:** Monthly  
- **Start date:** First day of current month  
- **End date:** Last day of current month  
- **Projected sales:** 85000  
- **Projected cost:** 32000  
---

## 6. Sales (optional)

Sales are normally created when you use **POS** or **Sales → Create**. No need to pre-enter sample sales unless you want test data for reports; you can just run the app and make sales as you go.

---

## Order summary

1. **Categories** (4)  
2. **Products** (12)  
3. **Inventory Items** (6)  
4. **Product Ingredients** (per product, as in section 4)  
5. **Budget** (optional)  
6. **Sales** (as you sell; optional to pre-fill)
