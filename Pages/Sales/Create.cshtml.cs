using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Sales
{
    [Authorize(Roles = "Barista")]
    public class CreateModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IInventoryService _inventoryService;

        public CreateModel(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IInventoryService inventoryService)
        {
            _context = context;
            _userManager = userManager;
            _inventoryService = inventoryService;
        }

        public IList<Product> Products { get; set; } = new List<Product>();
        public Dictionary<int, int> AvailableQuantity { get; set; } = new();
        public SelectList ProductOptions { get; private set; } = null!;

        [BindProperty]
        public DateTime SaleDate { get; set; } = DateTime.UtcNow;

        [BindProperty]
        public List<SaleLineInput> Lines { get; set; } = new();

        public decimal Total { get; private set; }

        public class SaleLineInput
        {
            public int ProductId { get; set; }
            [Range(0, 1000)]
            public int Quantity { get; set; }
        }

        public async Task OnGetAsync()
        {
            await LoadAsync();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            await LoadAsync();

            var validLines = Lines
                .Where(l => l.ProductId > 0 && l.Quantity > 0)
                .ToList();

            if (validLines.Count == 0)
            {
                ModelState.AddModelError(string.Empty, "Add at least one product with quantity.");
                return Page();
            }

            Total = 0m;
            foreach (var line in validLines)
            {
                var product = Products.FirstOrDefault(p => p.ProductId == line.ProductId);
                if (product == null)
                {
                    ModelState.AddModelError(string.Empty, "Selected product was not found.");
                    return Page();
                }
                var available = AvailableQuantity.GetValueOrDefault(product.ProductId, 999);
                if (line.Quantity > available)
                {
                    ModelState.AddModelError(string.Empty, $"Not enough stock for {product.ProductName} (available: {available}).");
                    return Page();
                }
                Total += product.Price * line.Quantity;
            }

            var currentUserId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(currentUserId))
                return RedirectToPage("/Account/Login", new { area = "Identity" });

            var saleLines = validLines.Select(l => new SaleLineDto(l.ProductId, l.Quantity)).ToList();

            try
            {
                using var tx = await _context.Database.BeginTransactionAsync();

                var sale = new Sale
                {
                    UserId = currentUserId,
                    SaleDate = SaleDate.Kind == DateTimeKind.Utc ? SaleDate : DateTime.SpecifyKind(SaleDate, DateTimeKind.Utc),
                    TotalAmount = Total
                };
                _context.Sales.Add(sale);
                await _context.SaveChangesAsync();

                foreach (var line in validLines)
                {
                    var product = Products.First(p => p.ProductId == line.ProductId);
                    _context.SaleDetails.Add(new SaleDetail
                    {
                        SaleId = sale.SaleId,
                        ProductId = product.ProductId,
                        Quantity = line.Quantity,
                        Subtotal = product.Price * line.Quantity
                    });
                }

                await _inventoryService.ProcessStockOutForSaleAsync(saleLines, currentUserId);
                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                TempData["SaleMessage"] = $"Sale #{sale.SaleId} created. Total: ₱{Total:N2}.";
                return RedirectToPage("./Index");
            }
            catch (InsufficientInventoryException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return Page();
            }
        }

        private async Task LoadAsync()
        {
            Products = await _context.Products.OrderBy(p => p.ProductName).ToListAsync();
            ProductOptions = new SelectList(Products, nameof(Product.ProductId), nameof(Product.ProductName));

            AvailableQuantity = new Dictionary<int, int>();
            foreach (var p in Products)
            {
                AvailableQuantity[p.ProductId] = await _inventoryService.GetAvailableQuantityAsync(p.ProductId);
            }

            if (Lines.Count == 0)
            {
                for (var i = 0; i < 5; i++)
                    Lines.Add(new SaleLineInput());
            }
        }
    }
}
