using CoffeeXP_MIS.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Admin.Plans;

[Authorize(Roles = "SuperAdmin")]
public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _db;

    public IndexModel(ApplicationDbContext db)
    {
        _db = db;
    }

    public List<PlanVm> Plans { get; set; } = new();

    public class PlanVm
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public decimal Price { get; set; }
        public string BillingCycle { get; set; } = "";
        public int MaxUsers { get; set; }
        public bool IsActive { get; set; }
    }

    public async Task OnGetAsync()
    {
        Plans = await _db.Plans.AsNoTracking()
            .OrderBy(p => p.Price)
            .Select(p => new PlanVm { Id = p.Id, Name = p.Name, Price = p.Price, BillingCycle = p.BillingCycle, MaxUsers = p.MaxUsers, IsActive = p.IsActive })
            .ToListAsync();
    }
}
