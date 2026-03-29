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
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Identity;

namespace CoffeeXP_MIS.Pages.Products
{
    [Authorize(Roles = "Admin")]
    public class DeleteModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly IAuditService _auditService;
        private readonly UserManager<ApplicationUser> _userManager;

        private readonly IArchiveService _archiveService;

        public DeleteModel(ApplicationDbContext context, IAuditService auditService, UserManager<ApplicationUser> userManager, IArchiveService archiveService)
        {
            _context = context;
            _auditService = auditService;
            _userManager = userManager;
            _archiveService = archiveService;
        }

        [BindProperty]
        public Product Product { get; set; } = default!;

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products.IgnoreQueryFilters().Include(p => p.Category).FirstOrDefaultAsync(m => m.ProductId == id);

            if (product == null)
            {
                return NotFound();
            }
            else
            {
                Product = product;
            }
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                Product = product;
                var name = product.ProductName;
                var pid = product.ProductId;
                await _archiveService.SoftDeleteProductAsync(pid);
                var uid = _userManager.GetUserId(User);
                if (!string.IsNullOrEmpty(uid))
                    await _auditService.LogAsync(uid, $"ProductDeactivated: {name} (ID: {pid})");
            }

            TempData["SuccessMessage"] = "Product deactivated (soft deleted).";
            return RedirectToPage("./Index");
        }
    }
}
