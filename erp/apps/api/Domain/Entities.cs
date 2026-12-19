using System.ComponentModel.DataAnnotations;

namespace BliniGroup.Api.Domain;

public abstract class Entity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public enum EntityStatus { Active, Inactive }
public enum UserStatus { Active, Blocked, Invited }
public enum ProductStatus { Active, Inactive, Discontinued }
public enum MovementType { Purchase, Sale, Return, TransferIn, TransferOut, Adjustment, Damage, Loss, Reservation, Release }
public enum OrderStatus { Draft, Ordered, PartiallyReceived, Received, Cancelled }
public enum SalesStatus { Draft, Confirmed, PartiallyInvoiced, Invoiced, Cancelled }
public enum InvoiceStatus { Draft, Issued, PartiallyPaid, Paid, Overdue, Cancelled }
public enum CustomerType { Individual, Company }
public enum PaymentDirection { Received, Paid }

public sealed class Role : Entity
{
    [MaxLength(80)] public string Name { get; set; } = "";
    [MaxLength(300)] public string? Description { get; set; }
    public bool IsSystem { get; set; }
    public ICollection<User> Users { get; set; } = [];
    public ICollection<RolePermission> RolePermissions { get; set; } = [];
}

public sealed class Permission : Entity
{
    [MaxLength(100)] public string Code { get; set; } = "";
    [MaxLength(300)] public string? Description { get; set; }
    public ICollection<RolePermission> RolePermissions { get; set; } = [];
}

public sealed class RolePermission
{
    public Guid RoleId { get; set; }
    public Role Role { get; set; } = null!;
    public Guid PermissionId { get; set; }
    public Permission Permission { get; set; } = null!;
}

public sealed class User : Entity
{
    [MaxLength(180)] public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    [MaxLength(80)] public string FirstName { get; set; } = "";
    [MaxLength(80)] public string LastName { get; set; } = "";
    [MaxLength(40)] public string? Phone { get; set; }
    public string? AvatarUrl { get; set; }
    public UserStatus Status { get; set; } = UserStatus.Active;
    public Guid RoleId { get; set; }
    public Role Role { get; set; } = null!;
    public string? RefreshTokenHash { get; set; }
    public DateTime? RefreshTokenExpiry { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public int FailedLoginCount { get; set; }
    public DateTime? LockedUntil { get; set; }
    public bool TwoFactorEnabled { get; set; }
}

public sealed class Category : Entity
{
    [MaxLength(120)] public string Name { get; set; } = "";
    [MaxLength(500)] public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public EntityStatus Status { get; set; } = EntityStatus.Active;
    public ICollection<Subcategory> Subcategories { get; set; } = [];
    public ICollection<Product> Products { get; set; } = [];
}

public sealed class Subcategory : Entity
{
    [MaxLength(120)] public string Name { get; set; } = "";
    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public EntityStatus Status { get; set; } = EntityStatus.Active;
}

public sealed class Product : Entity
{
    [MaxLength(200)] public string Name { get; set; } = "";
    [MaxLength(80)] public string Sku { get; set; } = "";
    [MaxLength(80)] public string Barcode { get; set; } = "";
    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public Guid? SubcategoryId { get; set; }
    public Subcategory? Subcategory { get; set; }
    [MaxLength(100)] public string? Brand { get; set; }
    [MaxLength(100)] public string? Model { get; set; }
    [MaxLength(2000)] public string? Description { get; set; }
    [MaxLength(30)] public string Unit { get; set; } = "copë";
    public decimal PurchasePrice { get; set; }
    public decimal CustomsDutyAmount { get; set; }
    public decimal ImportVatAmount { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal? WholesalePrice { get; set; }
    public decimal? DiscountPrice { get; set; }
    public decimal VatPercent { get; set; } = 18;
    public decimal MinStock { get; set; }
    public decimal? MaxStock { get; set; }
    public ProductStatus Status { get; set; } = ProductStatus.Active;
    public DateTime? DeletedAt { get; set; }
    public ICollection<ProductImage> Images { get; set; } = [];
    public ICollection<ProductDocument> Documents { get; set; } = [];
    public ICollection<Stock> Stocks { get; set; } = [];
}

public sealed class ProductImage : Entity
{
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public string Url { get; set; } = "";
    [MaxLength(200)] public string? Alt { get; set; }
    public bool IsPrimary { get; set; }
    public int SortOrder { get; set; }
}

public sealed class ProductDocument : Entity
{
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    [MaxLength(200)] public string Name { get; set; } = "";
    public string Url { get; set; } = "";
    [MaxLength(100)] public string? MimeType { get; set; }
}

public sealed class Warehouse : Entity
{
    [MaxLength(150)] public string Name { get; set; } = "";
    [MaxLength(300)] public string Address { get; set; } = "";
    [MaxLength(150)] public string? ManagerName { get; set; }
    [MaxLength(40)] public string? Phone { get; set; }
    public decimal? Capacity { get; set; }
    public EntityStatus Status { get; set; } = EntityStatus.Active;
    public ICollection<WarehouseLocation> Locations { get; set; } = [];
    public ICollection<Stock> Stocks { get; set; } = [];
}

public sealed class WarehouseLocation : Entity
{
    public Guid WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;
    [MaxLength(50)] public string Code { get; set; } = "";
    [MaxLength(40)] public string? Zone { get; set; }
    [MaxLength(40)] public string? Rack { get; set; }
    [MaxLength(40)] public string? Shelf { get; set; }
    [MaxLength(40)] public string? Bin { get; set; }
}

public sealed class Stock : Entity
{
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public Guid WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;
    public Guid? LocationId { get; set; }
    public WarehouseLocation? Location { get; set; }
    public decimal Quantity { get; set; }
    public decimal Reserved { get; set; }
    public decimal Available => Quantity - Reserved;
}

public sealed class StockMovement : Entity
{
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public Guid WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;
    public decimal Quantity { get; set; }
    public MovementType Type { get; set; }
    [MaxLength(100)] public string? ReferenceNumber { get; set; }
    [MaxLength(80)] public string? ReferenceType { get; set; }
    public Guid? ReferenceId { get; set; }
    public decimal BalanceAfter { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    [MaxLength(1000)] public string? Notes { get; set; }
}

public sealed class Supplier : Entity
{
    [MaxLength(200)] public string Name { get; set; } = "";
    [MaxLength(80)] public string? BusinessNumber { get; set; }
    [MaxLength(80)] public string? VatNumber { get; set; }
    [MaxLength(150)] public string? ContactPerson { get; set; }
    [MaxLength(40)] public string? Phone { get; set; }
    [MaxLength(180)] public string? Email { get; set; }
    [MaxLength(300)] public string? Address { get; set; }
    [MaxLength(80)] public string Country { get; set; } = "Kosovë";
    public int PaymentTerms { get; set; }
    [MaxLength(1000)] public string? Notes { get; set; }
    public EntityStatus Status { get; set; } = EntityStatus.Active;
    public ICollection<SupplierProduct> Products { get; set; } = [];
}

public sealed class SupplierProduct
{
    public Guid SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    [MaxLength(80)] public string? SupplierSku { get; set; }
    public decimal? LastPrice { get; set; }
}

public sealed class Customer : Entity
{
    [MaxLength(200)] public string Name { get; set; } = "";
    public CustomerType Type { get; set; } = CustomerType.Company;
    [MaxLength(80)] public string? BusinessNumber { get; set; }
    [MaxLength(80)] public string? VatNumber { get; set; }
    [MaxLength(40)] public string? Phone { get; set; }
    [MaxLength(180)] public string? Email { get; set; }
    [MaxLength(300)] public string? Address { get; set; }
    [MaxLength(100)] public string? City { get; set; }
    [MaxLength(80)] public string Country { get; set; } = "Kosovë";
    public decimal CreditLimit { get; set; }
    public int PaymentTerms { get; set; }
    [MaxLength(1000)] public string? Notes { get; set; }
    public EntityStatus Status { get; set; } = EntityStatus.Active;
}

public sealed class Quotation : DocumentBase
{
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public DateTime? ValidUntil { get; set; }
    [MaxLength(30)] public string Status { get; set; } = "DRAFT";
    public ICollection<QuotationItem> Items { get; set; } = [];
}

public sealed class QuotationItem : Entity
{
    public Guid QuotationId { get; set; }
    public Quotation Quotation { get; set; } = null!;
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal VatPercent { get; set; } = 18;
    public decimal Total { get; set; }
}

public abstract class DocumentBase : Entity
{
    [MaxLength(80)] public string Number { get; set; } = "";
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Vat { get; set; }
    public decimal Total { get; set; }
    [MaxLength(1000)] public string? Notes { get; set; }
}

public sealed class Purchase : DocumentBase
{
    public Guid SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;
    public Guid WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;
    public OrderStatus Status { get; set; } = OrderStatus.Draft;
    public DateTime? ExpectedDeliveryDate { get; set; }
    public decimal PaidAmount { get; set; }
    public ICollection<PurchaseItem> Items { get; set; } = [];
    public ICollection<PurchasePayment> Payments { get; set; } = [];
}

public sealed class PurchaseItem : Entity
{
    public Guid PurchaseId { get; set; }
    public Purchase Purchase { get; set; } = null!;
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public decimal Quantity { get; set; }
    public decimal ReceivedQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal VatPercent { get; set; } = 18;
    public decimal Total { get; set; }
}

public sealed class PurchasePayment : Entity
{
    public Guid PurchaseId { get; set; }
    public Purchase Purchase { get; set; } = null!;
    public decimal Amount { get; set; }
    [MaxLength(50)] public string PaymentMethod { get; set; } = "Bank transfer";
    [MaxLength(120)] public string? Reference { get; set; }
    public DateTime PaidAt { get; set; } = DateTime.UtcNow;
}

public sealed class SalesOrder : DocumentBase
{
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public Guid SalesAgentId { get; set; }
    public User SalesAgent { get; set; } = null!;
    public Guid WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;
    public SalesStatus Status { get; set; } = SalesStatus.Draft;
    [MaxLength(40)] public string PaymentStatus { get; set; } = "UNPAID";
    [MaxLength(40)] public string DeliveryStatus { get; set; } = "PENDING";
    public ICollection<SalesOrderItem> Items { get; set; } = [];
}

public sealed class SalesOrderItem : Entity
{
    public Guid SalesOrderId { get; set; }
    public SalesOrder SalesOrder { get; set; } = null!;
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public decimal Quantity { get; set; }
    public decimal InvoicedQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal VatPercent { get; set; } = 18;
    public decimal Total { get; set; }
}

public sealed class Invoice : DocumentBase
{
    [MaxLength(30)] public string Type { get; set; } = "INVOICE";
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public Guid? SalesOrderId { get; set; }
    public SalesOrder? SalesOrder { get; set; }
    public Guid WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;
    public DateTime? IssuedAt { get; set; }
    public DateTime? DueAt { get; set; }
    public decimal PaidAmount { get; set; }
    [MaxLength(50)] public string? PaymentMethod { get; set; }
    [MaxLength(500)] public string? CancelReason { get; set; }
    public DateTime? CancelledAt { get; set; }
    public ICollection<InvoiceItem> Items { get; set; } = [];
    public ICollection<Payment> Payments { get; set; } = [];
}

public sealed class InvoiceItem : Entity
{
    public Guid InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    [MaxLength(300)] public string? Description { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal VatPercent { get; set; } = 18;
    public decimal Total { get; set; }
}

public sealed class Payment : Entity
{
    public Guid? InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }
    public Guid? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public PaymentDirection Direction { get; set; } = PaymentDirection.Received;
    public decimal Amount { get; set; }
    [MaxLength(50)] public string PaymentMethod { get; set; } = "Cash";
    [MaxLength(120)] public string? Reference { get; set; }
    public DateTime PaidAt { get; set; } = DateTime.UtcNow;
    [MaxLength(500)] public string? Notes { get; set; }
}

public sealed class GoodsReturn : DocumentBase
{
    [MaxLength(20)] public string Type { get; set; } = "SALES";
    public Guid? InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }
    [MaxLength(500)] public string Reason { get; set; } = "";
    [MaxLength(30)] public string Status { get; set; } = "DRAFT";
    public ICollection<ReturnItem> Items { get; set; } = [];
}

public sealed class ReturnItem : Entity
{
    public Guid ReturnId { get; set; }
    public GoodsReturn Return { get; set; } = null!;
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Total { get; set; }
}

public sealed class ExpenseCategory : Entity
{
    [MaxLength(120)] public string Name { get; set; } = "";
    public ICollection<Expense> Expenses { get; set; } = [];
}

public sealed class Expense : Entity
{
    public Guid CategoryId { get; set; }
    public ExpenseCategory Category { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateTime Date { get; set; }
    [MaxLength(50)] public string PaymentMethod { get; set; } = "Cash";
    [MaxLength(1000)] public string Description { get; set; } = "";
    public string? AttachmentUrl { get; set; }
    public Guid CreatedById { get; set; }
    public User CreatedBy { get; set; } = null!;
}

public sealed class AuditLog : Entity
{
    public Guid? UserId { get; set; }
    public User? User { get; set; }
    [MaxLength(100)] public string Action { get; set; } = "";
    [MaxLength(100)] public string EntityType { get; set; } = "";
    public Guid? EntityId { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    [MaxLength(80)] public string? IpAddress { get; set; }
    [MaxLength(300)] public string? UserAgent { get; set; }
}

public sealed class Notification : Entity
{
    public Guid? UserId { get; set; }
    public User? User { get; set; }
    [MaxLength(50)] public string Type { get; set; } = "SYSTEM";
    [MaxLength(180)] public string Title { get; set; } = "";
    [MaxLength(1000)] public string Message { get; set; } = "";
    public string? Link { get; set; }
    public DateTime? ReadAt { get; set; }
}

public sealed class Setting : Entity
{
    [MaxLength(120)] public string Key { get; set; } = "";
    public string Value { get; set; } = "{}";
    [MaxLength(80)] public string Group { get; set; } = "general";
}
