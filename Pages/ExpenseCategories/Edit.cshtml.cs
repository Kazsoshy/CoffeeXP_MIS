using System.ComponentModel.DataAnnotations;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.ExpenseCategories;

[Authorize(Roles = "Accountant")]
public class EditModel : PageModel
{
    private readonly ApplicationDbContext _db;
    private readonly ITenantProvider _tenantProvider;

    public EditModel(ApplicationDbContext db, ITenantProvider tenantProvider)
    {
        _db = db;
        _tenantProvider = tenantProvider;
    }

    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public sealed class InputModel
    {
        [Required, MaxLength(100)]
        [Display(Name = "Category name")]
        public string Name { get; set; } = string.Empty;
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (!_tenantProvider.CurrentBusinessId.HasValue)
            return RedirectToPage("/NoBusinessAssigned");

        var cat = await _db.ExpenseCategories.AsNoTracking().FirstOrDefaultAsync(c => c.ExpenseCategoryId == id);
        if (cat == null) return NotFound();
        Id = id;
        Input = new InputModel { Name = cat.Name };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!_tenantProvider.CurrentBusinessId.HasValue)
            return RedirectToPage("/NoBusinessAssigned");

        if (!ModelState.IsValid)
            return Page();

        var cat = await _db.ExpenseCategories.FirstOrDefaultAsync(c => c.ExpenseCategoryId == Id);
        if (cat == null) return NotFound();

        cat.Name = Input.Name.Trim();
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Category updated.";
        return RedirectToPage("Index");
    }
}

