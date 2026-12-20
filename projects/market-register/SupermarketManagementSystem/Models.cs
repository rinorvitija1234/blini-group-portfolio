namespace SupermarketManagementSystem;

public sealed record CurrentUser(int UserId, string Username, string FullName, string Role);

public sealed class Product
{
    public int ProductID { get; set; }
    public string Barcode { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal PurchasePrice { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal QuantityInStock { get; set; }
    public string Unit { get; set; } = "cope";
    public DateTime? ExpiryDate { get; set; }
    public string Supplier { get; set; } = "";
    public decimal VAT { get; set; } = 18;
    public string Status { get; set; } = "Aktiv";
}

public sealed class CartItem
{
    public int ProductID { get; set; }
    public string Barcode { get; set; } = "";
    public string ProductName { get; set; } = "";
    public decimal Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal VAT { get; set; }
    public decimal LineTotal => Quantity * UnitPrice;
}
