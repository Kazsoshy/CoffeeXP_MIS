using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CoffeeXP_MIS.Pages.Admin.Settings;

[Authorize(Roles = "SuperAdmin")]
public class IndexModel : PageModel
{
    public void OnGet()
    {
    }
}
