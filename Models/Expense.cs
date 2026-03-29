using System.ComponentModel.DataAnnotations;

namespace CoffeeXP_MIS.Models;

/// <summary>
/// Expense record (Expenses). recorded_by references AspNetUsers.Id.
/// </summary>
public sealed class Expense
{
    public int ExpenseId { get; set; }
    public int BusinessId { get; set; }
    public Business? Business { get; set; }

    public int? ExpenseCategoryId { get; set; }
    public ExpenseCategory? ExpenseCategory { get; set; }

    [Required, MaxLength(200)]
    [Display(Name = "Expense name")]
    public string ExpenseName { get; set; } = string.Empty;

    [Range(0, double.MaxValue)]
    [Display(Name = "Amount")]
    public decimal Amount { get; set; }

    [Display(Name = "Expense date")]
    public DateTime ExpenseDate { get; set; }

    [Required, MaxLength(450)]
    public string RecordedByUserId { get; set; } = string.Empty;

    // Legacy category text (kept for backward compatibility/migration).
    [MaxLength(100)]
    public string Category { get; set; } = string.Empty;

    [MaxLength(500)]
    [Display(Name = "Notes")]
    public string? Notes { get; set; }

    [MaxLength(500)]
    [Display(Name = "Receipt")]
    public string? ReceiptUrl { get; set; }

    public DateTime? DeletedAt { get; set; }
}
