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
    public class EditModel : PageModel
    {
        private readonly CoffeeXP_MIS.Data.ApplicationDbContext _context;

        public EditModel(CoffeeXP_MIS.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public SaleDetail SaleDetail { get; set; } = default!;

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var saledetail =  await _context.SaleDetails.FirstOrDefaultAsync(m => m.SaleDetailId == id);
            if (saledetail == null)
            {
                return NotFound();
            }
            SaleDetail = saledetail;
           ViewData["ProductId"] = new SelectList(_context.Products, "ProductId", "ProductName");
           ViewData["SaleId"] = new SelectList(_context.Sales, "SaleId", "UserId");
            return Page();
        }

        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more information, see https://aka.ms/RazorPagesCRUD.
        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                ViewData["ProductId"] = new SelectList(_context.Products, "ProductId", "ProductName", SaleDetail.ProductId);
                ViewData["SaleId"] = new SelectList(_context.Sales, "SaleId", "SaleId", SaleDetail.SaleId);
                return Page();
            }

            // Recalculate subtotal based on current product price * quantity
            var product = await _context.Products.FindAsync(SaleDetail.ProductId);
            if (product != null)
            {
                SaleDetail.Subtotal = product.Price * SaleDetail.Quantity;
            }

            _context.Attach(SaleDetail).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();

                // After saving detail, update parent sale total
                var sale = await _context.Sales
                    .Include(s => s.SaleDetails)
                    .FirstOrDefaultAsync(s => s.SaleId == SaleDetail.SaleId);

                if (sale != null)
                {
                    sale.TotalAmount = sale.SaleDetails.Sum(d => d.Subtotal);
                    await _context.SaveChangesAsync();
                }
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!SaleDetailExists(SaleDetail.SaleDetailId))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return RedirectToPage("./Index");
        }

        private bool SaleDetailExists(int id)
        {
            return _context.SaleDetails.Any(e => e.SaleDetailId == id);
        }
    }
}
