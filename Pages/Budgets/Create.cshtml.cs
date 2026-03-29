using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;

namespace CoffeeXP_MIS.Pages.Budgets;

[Authorize(Roles = "Admin")]
public class CreateModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly IAuditService _auditService;

    public CreateModel(ApplicationDbContext context, IAuditService auditService)
    {
        _context = context;
        _auditService = auditService;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required, MaxLength(50)]
        public string PeriodType { get; set; } = "Monthly";

        [Required]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; } = DateTime.UtcNow;

        [Required]
        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; } = DateTime.UtcNow.AddMonths(1);

        [Range(0, double.MaxValue)]
        public decimal ProjectedSales { get; set; }

        [Range(0, double.MaxValue)]
        public decimal ProjectedCost { get; set; }
    }

    public IActionResult OnGet()
    {
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (Input.StartDate > Input.EndDate)
            ModelState.AddModelError(string.Empty, "Start date must be on or before end date.");

        if (!ModelState.IsValid)
            return Page();

        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return RedirectToPage("/Account/Login", new { area = "Identity" });

        var budget = new Budget
        {
            PeriodType = Input.PeriodType,
            StartDate = DateOnly.FromDateTime(Input.StartDate),
            EndDate = DateOnly.FromDateTime(Input.EndDate),
            ProjectedSales = Input.ProjectedSales,
            ProjectedCost = Input.ProjectedCost,
            ActualSales = 0,
            ActualCost = 0,
            Status = "Active",
            CreatedAt = DateTime.UtcNow,
            CreatedByUserId = userId
        };
        _context.Budgets.Add(budget);
        await _context.SaveChangesAsync();

        await _auditService.LogAsync(userId, $"BudgetCreated: {Input.PeriodType} {Input.StartDate:yyyy-MM-dd} to {Input.EndDate:yyyy-MM-dd} (Sales: {Input.ProjectedSales:N0}, Cost: {Input.ProjectedCost:N0})");

        return RedirectToPage("Index");
    }
}
