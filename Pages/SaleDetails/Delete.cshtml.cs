using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.SaleDetails;

[Authorize(Roles = "Admin,SuperAdmin")]
public class DeleteModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public DeleteModel(ApplicationDbContext context)
    {
        _context = context;
    }

    [BindProperty]
    public SaleDetail SaleDetail { get; set; } = default!;

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id == null) return NotFound();
        var saledetail = await _context.SaleDetails.FirstOrDefaultAsync(m => m.SaleDetailId == id);
        if (saledetail == null) return NotFound();
        SaleDetail = saledetail;
        return Page();
    }

    public Task<IActionResult> OnPostAsync(int? id)
    {
        if (id == null) return Task.FromResult<IActionResult>(NotFound());
        throw new FinancialRecordsGuardException();
    }
}
