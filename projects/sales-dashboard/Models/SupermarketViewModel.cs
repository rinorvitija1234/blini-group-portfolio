namespace SupermarketManagementSystem.Models;

public class SupermarketViewModel
{
    public required string DatabasePath { get; init; }
    public required IReadOnlyList<MetricCard> Metrics { get; init; }
    public required IReadOnlyList<ProductRow> Products { get; init; }
    public required IReadOnlyList<CategoryRow> Categories { get; init; }
    public required IReadOnlyList<SupplierRow> Suppliers { get; init; }
    public required IReadOnlyList<StaffRow> Staff { get; init; }
    public required IReadOnlyList<StockAlertRow> StockAlerts { get; init; }
    public required IReadOnlyList<ReportRow> Reports { get; init; }
    public required IReadOnlyList<SaleRow> RecentSales { get; init; }
    public string? Message { get; init; }
}

public class MetricCard
{
    public required string Label { get; init; }
    public required string Value { get; init; }
}

public class ProductRow
{
    public int ProductId { get; init; }
    public required string Barcode { get; init; }
    public required string ProductName { get; init; }
    public required string Category { get; init; }
    public decimal PurchasePrice { get; init; }
    public decimal SellingPrice { get; init; }
    public decimal QuantityInStock { get; init; }
    public required string Unit { get; init; }
    public required string ExpiryDate { get; init; }
    public required string Supplier { get; init; }
    public decimal Vat { get; init; }
    public required string Status { get; init; }
}

public class CategoryRow
{
    public int CategoryId { get; init; }
    public required string CategoryName { get; init; }
}

public class SupplierRow
{
    public int SupplierId { get; init; }
    public required string SupplierName { get; init; }
    public required string Phone { get; init; }
    public required string Email { get; init; }
    public required string Address { get; init; }
    public required string CompanyName { get; init; }
}

public class StaffRow
{
    public int StaffId { get; init; }
    public required string FullName { get; init; }
    public required string Role { get; init; }
    public required string Phone { get; init; }
    public required string Email { get; init; }
    public decimal Salary { get; init; }
    public required string WorkSchedule { get; init; }
    public required string Status { get; init; }
}

public class StockAlertRow
{
    public required string ProductName { get; init; }
    public required string AlertType { get; init; }
    public required string Details { get; init; }
}

public class ReportRow
{
    public required string ReportName { get; init; }
    public required string Value { get; init; }
    public required string Details { get; init; }
}

public class SaleRow
{
    public int SaleId { get; init; }
    public required string SoldAt { get; init; }
    public required string Cashier { get; init; }
    public decimal Total { get; init; }
    public required string PaymentMethod { get; init; }
}
