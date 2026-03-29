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
    public class DetailsModel : PageModel
    {
        private readonly CoffeeXP_MIS.Data.ApplicationDbContext _context;

        public DetailsModel(CoffeeXP_MIS.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        public SaleDetail SaleDetail { get; set; } = default!;

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var saledetail = await _context.SaleDetails.FirstOrDefaultAsync(m => m.SaleDetailId == id);
            if (saledetail == null)
            {
                return NotFound();
            }
            else
            {
                SaleDetail = saledetail;
            }
            return Page();
        }
    }
}
