using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CoffeeXP_MIS.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Reports
{
    [Authorize(Roles = "Manager,Admin,SuperAdmin")]
    public class OperationsDepartmentReportModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public OperationsDepartmentReportModel(ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty(SupportsGet = true)]
        public DateTime? StartDate { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? EndDate { get; set; }

        public int LowStockCount { get; set; }
        public decimal TotalInventoryValueAtCost { get; set; }
        public int PendingStockRequests { get; set; }
        public int ApprovedStockRequests { get; set; }
        public int RejectedStockRequests { get; set; }
        public int RestockLogsCount { get; set; }
        public decimal EstimatedInventoryTurnover { get; set; }

        public List<LowStockItemRow> LowStockItems { get; set; } = new();
        public List<StockRequestSummaryRow> StockRequestSummary { get; set; } = new();
        public List<ConsumedInventoryRow> TopConsumedItems { get; set; } = new();

        public async Task OnGetAsync()
        {
            var (periodStart, periodEnd, today, defaultStart) = GetPeriod();

            LowStockItems = await _context.InventoryItems
                .Where(ii => ii.CurrentStock < 10)
                .OrderBy(ii => ii.CurrentStock)
                .Select(ii => new LowStockItemRow
                {
                    ItemName = ii.ItemName,
                    CurrentStock = ii.CurrentStock,
                    ReorderLevel = ii.ReorderLevel,
                    Unit = ii.Unit
                })
                .Take(20)
                .ToListAsync();

            LowStockCount = LowStockItems.Count;
            TotalInventoryValueAtCost = await _context.InventoryItems.SumAsync(ii => ii.CurrentStock * ii.UnitCost);

            var stockRequests = await _context.StockRequests
                .Where(sr => sr.RequestedAt >= periodStart && sr.RequestedAt <= periodEnd)
                .Include(sr => sr.InventoryItem)
                .ToListAsync();

            PendingStockRequests = stockRequests.Count(sr => sr.Status == "Pending");
            ApprovedStockRequests = stockRequests.Count(sr => sr.Status == "Approved");
            RejectedStockRequests = stockRequests.Count(sr => sr.Status == "Rejected");

            StockRequestSummary = stockRequests
                .GroupBy(sr => sr.InventoryItem != null ? sr.InventoryItem.ItemName : "Unknown")
                .Select(g => new StockRequestSummaryRow
                {
                    ItemName = g.Key,
                    TotalQuantityRequested = g.Sum(x => x.QuantityRequested),
                    PendingCount = g.Count(x => x.Status == "Pending"),
                    ApprovedCount = g.Count(x => x.Status == "Approved"),
                    RejectedCount = g.Count(x => x.Status == "Rejected")
                })
                .OrderByDescending(x => x.TotalQuantityRequested)
                .Take(10)
                .ToList();

            RestockLogsCount = await _context.InventoryLogs
                .CountAsync(l => l.LogDate >= periodStart && l.LogDate <= periodEnd && l.ChangeType.Contains("Restock"));

            var saleIds = await _context.Sales
                .Where(s => s.Status != "Voided" && s.SaleDate >= periodStart && s.SaleDate <= periodEnd)
                .Select(s => s.SaleId)
                .ToListAsync();

            TopConsumedItems = new List<ConsumedInventoryRow>();
            decimal periodCogs = 0m;
            if (saleIds.Count > 0)
            {
                var consumed = await _context.SaleDetails
                    .Where(sd => saleIds.Contains(sd.SaleId))
                    .Join(_context.ProductIngredients, sd => sd.ProductId, pi => pi.ProductId, (sd, pi) => new { sd, pi })
                    .Join(_context.InventoryItems, x => x.pi.InventoryItemId, ii => ii.InventoryItemId, (x, ii) => new
                    {
                        ii.ItemName,
                        ii.Unit,
                        QuantityUsed = x.sd.Quantity * x.pi.QuantityRequired,
                        EstimatedCost = x.sd.Quantity * x.pi.QuantityRequired * ii.UnitCost
                    })
                    .ToListAsync();

                periodCogs = consumed.Sum(x => x.EstimatedCost);

                TopConsumedItems = consumed
                    .GroupBy(x => new { x.ItemName, x.Unit })
                    .Select(g => new ConsumedInventoryRow
                    {
                        ItemName = g.Key.ItemName,
                        Unit = g.Key.Unit,
                        QuantityUsed = g.Sum(x => x.QuantityUsed),
                        EstimatedCost = g.Sum(x => x.EstimatedCost)
                    })
                    .OrderByDescending(x => x.EstimatedCost)
                    .Take(10)
                    .ToList();
            }

            var estimatedAverageInventory = TotalInventoryValueAtCost > 0 ? TotalInventoryValueAtCost : 1;
            EstimatedInventoryTurnover = periodCogs / estimatedAverageInventory;

            if (!StartDate.HasValue) StartDate = defaultStart;
            if (!EndDate.HasValue) EndDate = today;
        }

        public async Task<IActionResult> OnGetExportCsvAsync(DateTime? startDate, DateTime? endDate)
        {
            StartDate = startDate;
            EndDate = endDate;
            await OnGetAsync();

            var csv = new StringBuilder();
            csv.AppendLine("Operations Department Report");
            csv.AppendLine($"Period,{StartDate:yyyy-MM-dd},{EndDate:yyyy-MM-dd}");
            csv.AppendLine("Metric,Value");
            csv.AppendLine($"Low Stock Count,{LowStockCount}");
            csv.AppendLine($"Total Inventory Value,{TotalInventoryValueAtCost:F2}");
            csv.AppendLine($"Pending Stock Requests,{PendingStockRequests}");
            csv.AppendLine($"Approved Stock Requests,{ApprovedStockRequests}");
            csv.AppendLine($"Rejected Stock Requests,{RejectedStockRequests}");
            csv.AppendLine($"Restock Logs,{RestockLogsCount}");
            csv.AppendLine($"Estimated Inventory Turnover,{EstimatedInventoryTurnover:F2}");
            csv.AppendLine();
            csv.AppendLine("Low Stock Items");
            csv.AppendLine("Item,Current Stock,Reorder Level,Unit");
            foreach (var i in LowStockItems)
                csv.AppendLine($"{EscapeCsv(i.ItemName)},{i.CurrentStock},{i.ReorderLevel},{EscapeCsv(i.Unit)}");
            csv.AppendLine();
            csv.AppendLine("Top Consumed Items");
            csv.AppendLine("Item,Quantity Used,Unit,Estimated Cost");
            foreach (var c in TopConsumedItems)
                csv.AppendLine($"{EscapeCsv(c.ItemName)},{c.QuantityUsed:F2},{EscapeCsv(c.Unit)},{c.EstimatedCost:F2}");

            var bytes = Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "text/csv", $"operations-department-report-{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
        }

        private (DateTime periodStart, DateTime periodEnd, DateTime today, DateTime defaultStart) GetPeriod()
        {
            var today = DateTime.UtcNow.Date;
            var defaultStart = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var periodStart = StartDate?.Date ?? defaultStart;
            var periodEnd = (EndDate?.Date ?? today).Date.AddDays(1).AddTicks(-1);
            if (periodEnd < periodStart) periodEnd = periodStart.AddDays(1).AddTicks(-1);
            return (periodStart, periodEnd, today, defaultStart);
        }

        private static string EscapeCsv(string value)
        {
            var safe = value.Replace("\"", "\"\"");
            return $"\"{safe}\"";
        }

        public class LowStockItemRow
        {
            public string ItemName { get; set; } = string.Empty;
            public int CurrentStock { get; set; }
            public int ReorderLevel { get; set; }
            public string Unit { get; set; } = string.Empty;
        }

        public class StockRequestSummaryRow
        {
            public string ItemName { get; set; } = string.Empty;
            public int TotalQuantityRequested { get; set; }
            public int PendingCount { get; set; }
            public int ApprovedCount { get; set; }
            public int RejectedCount { get; set; }
        }

        public class ConsumedInventoryRow
        {
            public string ItemName { get; set; } = string.Empty;
            public string Unit { get; set; } = string.Empty;
            public decimal QuantityUsed { get; set; }
            public decimal EstimatedCost { get; set; }
        }
    }
}
