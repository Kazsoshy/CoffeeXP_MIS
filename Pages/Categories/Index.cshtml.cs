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

namespace CoffeeXP_MIS.Pages.Categories
{
    [Authorize(Roles = "Admin")]
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly IArchiveService _archiveService;

        public IndexModel(ApplicationDbContext context, IArchiveService archiveService)
        {
            _context = context;
            _archiveService = archiveService;
        }

        public IList<Category> Category { get; set; } = default!;
        public bool ShowDeactivated { get; set; }

        public async Task OnGetAsync(bool showDeactivated = false)
        {
            ShowDeactivated = showDeactivated;
            var query = _context.Categories.AsQueryable();
            if (showDeactivated)
                query = query.IgnoreQueryFilters().Where(c => !c.IsActive);
            Category = await query.OrderBy(c => c.CategoryName).ToListAsync();
        }

        public async Task<IActionResult> OnPostRestoreAsync(int id)
        {
            try
            {
                await _archiveService.RestoreCategoryAsync(id);
                TempData["SuccessMessage"] = "Category restored.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["CategoryError"] = ex.Message;
            }
            return RedirectToPage("./Index", new { showDeactivated = true });
        }

        public async Task<IActionResult> OnPostPermanentDeleteAsync(int id)
        {
            try
            {
                await _archiveService.PermanentlyDeleteCategoryAsync(id);
                TempData["SuccessMessage"] = "Category permanently deleted.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["CategoryError"] = ex.Message;
            }
            return RedirectToPage("./Index", new { showDeactivated = true });
        }
    }
}
