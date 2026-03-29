namespace CoffeeXP_MIS.Services;

/// <summary>
/// Thrown when a sale cannot be fulfilled due to insufficient inventory (ingredients).
/// </summary>
public sealed class InsufficientInventoryException : InvalidOperationException
{
    public string? ProductName { get; }
    public string? ItemName { get; }
    public decimal Required { get; }
    public decimal Available { get; }

    public InsufficientInventoryException(string message)
        : base(message) { }

    public InsufficientInventoryException(string message, string? productName, string? itemName, decimal required, decimal available)
        : base(message)
    {
        ProductName = productName;
        ItemName = itemName;
        Required = required;
        Available = available;
    }
}
