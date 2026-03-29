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

namespace CoffeeXP_MIS.Pages.Categories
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
        public Category Category { get; set; } = default!;

        /// <summary>Number of active products in this category. If > 0, archive is blocked.</summary>
        public int ProductCount { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
                return NotFound();

            var category = await _context.Categories.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.CategoryId == id);
            if (category == null)
                return NotFound();

            Category = category;
            ProductCount = await _context.Products.CountAsync(p => p.CategoryId == id && p.IsActive);
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int? id)
        {
            if (id == null)
                return NotFound();

            var category = await _context.Categories.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.CategoryId == id);
            if (category == null)
                return NotFound();

            Category = category;
            try
            {
                await _archiveService.SoftDeleteCategoryAsync(id.Value);
                var uid = _userManager.GetUserId(User);
                if (!string.IsNullOrEmpty(uid))
                    await _auditService.LogAsync(uid, $"CategoryArchived: {category.CategoryName} (ID: {id})");
                TempData["SuccessMessage"] = "Category archived.";
                return RedirectToPage("./Index");
            }
            catch (InvalidOperationException ex)
            {
                TempData["CategoryError"] = ex.Message;
                ProductCount = await _context.Products.CountAsync(p => p.CategoryId == id && p.IsActive);
                return Page();
            }
        }
    }
}
