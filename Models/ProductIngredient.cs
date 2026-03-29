using System.ComponentModel.DataAnnotations;

namespace CoffeeXP_MIS.Models;

/// <summary>
/// Link between Product and InventoryItem with quantity required (Product_Ingredients).
/// </summary>
public sealed class ProductIngredient
{
    public int ProductIngredientId { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public int InventoryItemId { get; set; }
    public InventoryItem? InventoryItem { get; set; }

    [Range(0.0001, double.MaxValue)]
    public decimal QuantityRequired { get; set; }
}
