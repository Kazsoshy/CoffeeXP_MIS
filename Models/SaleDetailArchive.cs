namespace CoffeeXP_MIS.Models;

/// <summary>
/// Archive table for Sale_Details (moved with parent Sale).
/// </summary>
public sealed class SaleDetailArchive
{
    public int ArchiveDetailId { get; set; }
    public int BusinessId { get; set; }
    public int SaleDetailId { get; set; }
    public int SaleId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal Subtotal { get; set; }
    public DateTime ArchivedAt { get; set; }
}
