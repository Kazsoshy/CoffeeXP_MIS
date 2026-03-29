using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;

namespace CoffeeXP_MIS.Pages.Budgets;

[Authorize(Roles = "Admin")]
public class EditModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly IAuditService _auditService;

    public EditModel(ApplicationDbContext context, IAuditService auditService)
    {
        _context = context;
        _auditService = auditService;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public Budget? Budget { get; set; }
    public bool EndDateHasPassed => Budget != null && Budget.EndDate < DateOnly.FromDateTime(DateTime.UtcNow);

    public class InputModel
    {
        [Required, MaxLength(50)]
        public string PeriodType { get; set; } = "Monthly";

        [Required]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; }

        [Range(0, double.MaxValue)]
        public decimal ProjectedSales { get; set; }

        [Range(0, double.MaxValue)]
        public decimal ProjectedCost { get; set; }

        [MaxLength(20)]
        public string Status { get; set; } = "Active";
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Budget = await _context.Budgets.FindAsync(id);
        if (Budget == null) return NotFound();

        Input.PeriodType = Budget.PeriodType;
        Input.StartDate = Budget.StartDate.ToDateTime(TimeOnly.MinValue);
        Input.EndDate = Budget.EndDate.ToDateTime(TimeOnly.MinValue);
        Input.ProjectedSales = Budget.ProjectedSales;
        Input.ProjectedCost = Budget.ProjectedCost;
        Input.Status = Budget.Status;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        Budget = await _context.Budgets.FindAsync(id);
        if (Budget == null) return NotFound();

        if (Input.StartDate > Input.EndDate)
            ModelState.AddModelError(string.Empty, "Start date must be on or before end date.");

        if (!ModelState.IsValid)
            return Page();

        Budget.PeriodType = Input.PeriodType;
        Budget.StartDate = DateOnly.FromDateTime(Input.StartDate);
        Budget.EndDate = DateOnly.FromDateTime(Input.EndDate);
        Budget.ProjectedSales = Input.ProjectedSales;
        Budget.ProjectedCost = Input.ProjectedCost;
        Budget.Status = Input.Status;

        await _context.SaveChangesAsync();

        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";
        await _auditService.LogAsync(userId, $"BudgetUpdated: Id={id} {Input.PeriodType} {Input.StartDate:yyyy-MM-dd} to {Input.EndDate:yyyy-MM-dd} Status={Input.Status}");

        TempData["SuccessMessage"] = "Budget updated.";
        return RedirectToPage("Index");
    }
}
