using System.ComponentModel.DataAnnotations;

namespace CoffeeXP_MIS.Models;

public sealed class Product
{
    public int ProductId { get; set; }
    public int BusinessId { get; set; }
    public Business? Business { get; set; }

    [Required, MaxLength(200)]
    [Display(Name = "Product name")]
    public string ProductName { get; set; } = string.Empty;

    [Range(0, double.MaxValue, ErrorMessage = "Price must be 0 or greater.")]
    [Display(Name = "Price")]
    public decimal Price { get; set; }

    [Display(Name = "Category")]
    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime? DeletedAt { get; set; }

    public ICollection<SaleDetail> SaleDetails { get; set; } = new List<SaleDetail>();
    public ICollection<ProductIngredient> ProductIngredients { get; set; } = new List<ProductIngredient>();
}
