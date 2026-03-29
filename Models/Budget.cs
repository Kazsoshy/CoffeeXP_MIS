using System.ComponentModel.DataAnnotations;

namespace CoffeeXP_MIS.Models;

public sealed class Budget
{
    public int BudgetId { get; set; }
    public int BusinessId { get; set; }
    public Business? Business { get; set; }

    [Required, MaxLength(50)]
    public string PeriodType { get; set; } = string.Empty;

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "Projected sales must be 0 or greater.")]
    public decimal ProjectedSales { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "Projected cost must be 0 or greater.")]
    public decimal ProjectedCost { get; set; }

    /// <summary>Actual sales for this period (from Sales). Updated when budget list is loaded.</summary>
    public decimal ActualSales { get; set; }

    /// <summary>Actual cost for this period (from Expenses). Updated when budget list is loaded.</summary>
    public decimal ActualCost { get; set; }

    /// <summary>Active, Archived, or Completed.</summary>
    [Required, MaxLength(20)]
    public string Status { get; set; } = "Active";

    public DateTime CreatedAt { get; set; }

    // References AspNetUsers.Id (IdentityUser primary key)
    public string CreatedByUserId { get; set; } = string.Empty;
}

