using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;

namespace CoffeeXP_MIS.Pages.SaleDetails
{
    [Authorize(Roles = "Admin,SuperAdmin")]
    public class CreateModel : PageModel
    {
        private readonly CoffeeXP_MIS.Data.ApplicationDbContext _context;

        public CreateModel(CoffeeXP_MIS.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult OnGet()
        {
            ViewData["ProductId"] = new SelectList(_context.Products, "ProductId", "ProductName");
            ViewData["SaleId"] = new SelectList(_context.Sales, "SaleId", "SaleId");
            return Page();
        }

        [BindProperty]
        public SaleDetail SaleDetail { get; set; } = default!;

        // For more information, see https://aka.ms/RazorPagesCRUD.
        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                ViewData["ProductId"] = new SelectList(_context.Products, "ProductId", "ProductName", SaleDetail.ProductId);
                ViewData["SaleId"] = new SelectList(_context.Sales, "SaleId", "SaleId", SaleDetail.SaleId);
                return Page();
            }

            // Calculate subtotal from product price * quantity
            var product = await _context.Products.FindAsync(SaleDetail.ProductId);
            if (product != null)
            {
                SaleDetail.Subtotal = product.Price * SaleDetail.Quantity;
            }

            _context.SaleDetails.Add(SaleDetail);
            await _context.SaveChangesAsync();

            // Update the parent sale total from all its details
            var sale = await _context.Sales
                .Include(s => s.SaleDetails)
                .FirstOrDefaultAsync(s => s.SaleId == SaleDetail.SaleId);

            if (sale != null)
            {
                sale.TotalAmount = sale.SaleDetails.Sum(d => d.Subtotal);
                await _context.SaveChangesAsync();
            }

            return RedirectToPage("./Index");
        }
    }
}
