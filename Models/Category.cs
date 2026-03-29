using System.ComponentModel.DataAnnotations;

namespace CoffeeXP_MIS.Models;

public sealed class Category
{
    public int CategoryId { get; set; }
    public int BusinessId { get; set; }
    public Business? Business { get; set; }

    [Display(Name = "Category name")]
    public string CategoryName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    public DateTime? DeletedAt { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}

