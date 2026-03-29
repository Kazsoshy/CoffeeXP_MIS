using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Pages.SaleDetails
{
    [Authorize(Roles = "Manager,Admin,SuperAdmin,Accountant")]
    public class IndexModel : PageModel
    {
        private readonly CoffeeXP_MIS.Data.ApplicationDbContext _context;

        public IndexModel(CoffeeXP_MIS.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        public IList<SaleDetail> SaleDetail { get;set; } = default!;

        public async Task OnGetAsync()
        {
            SaleDetail = await _context.SaleDetails
                .Include(s => s.Product)
                .Include(s => s.Sale).ToListAsync();
        }
    }
}
