using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Sales;

[Authorize(Roles = "Admin,SuperAdmin")]
public class DeleteModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public DeleteModel(ApplicationDbContext context)
    {
        _context = context;
    }

    [BindProperty]
    public Sale Sale { get; set; } = default!;

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id == null) return NotFound();
        var sale = await _context.Sales.FirstOrDefaultAsync(m => m.SaleId == id);
        if (sale == null) return NotFound();
        Sale = sale;
        return Page();
    }

    public Task<IActionResult> OnPostAsync(int? id)
    {
        if (id == null) return Task.FromResult<IActionResult>(NotFound());
        throw new FinancialRecordsGuardException();
    }
}
