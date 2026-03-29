using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CoffeeXP_MIS.Pages.Sales;

[Authorize(Roles = "Barista,Manager,Admin,Accountant")]
public class EditModel : PageModel
{
    public IActionResult OnGet(int? id)
    {
        TempData["SaleMessage"] = "Sales are not editable. Use Void for corrections.";
        return RedirectToPage("./Index");
    }

    public IActionResult OnPost()
    {
        TempData["SaleMessage"] = "Sales are not editable. Use Void for corrections.";
        return RedirectToPage("./Index");
    }
}
