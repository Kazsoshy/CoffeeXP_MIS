namespace CoffeeXP_MIS.Models;

public sealed class SaleDetail
{
    public int SaleDetailId { get; set; }

    public int SaleId { get; set; }
    public Sale? Sale { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public int Quantity { get; set; }
    public decimal Subtotal { get; set; }
}

