using System.ComponentModel.DataAnnotations;

namespace CoffeeXP_MIS.Models;

public sealed class ExpenseCategory
{
    public int ExpenseCategoryId { get; set; }
    public int BusinessId { get; set; }
    public Business? Business { get; set; }

    [Required, MaxLength(100)]
    [Display(Name = "Category name")]
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    public DateTime? DeletedAt { get; set; }

    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
}

