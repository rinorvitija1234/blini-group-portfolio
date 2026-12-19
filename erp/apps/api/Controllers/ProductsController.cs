using System.ComponentModel.DataAnnotations;
using BliniGroup.Api.Data;
using BliniGroup.Api.Domain;
using BliniGroup.Api.Security;
using BliniGroup.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BliniGroup.Api.Controllers;

[ApiController, Authorize, Route("api/products")]
public sealed class ProductsController(AppDbContext db, AuditService audit) : ControllerBase
{
    public sealed record ProductRequest(
        [Required, MaxLength(200)] string Name, [MaxLength(80)] string? Sku, [MaxLength(80)] string? Barcode,
        Guid CategoryId, Guid? SubcategoryId, string? Brand, string? Model, string? Description,
        [Required] string Unit, [Range(0, double.MaxValue)] decimal PurchasePrice,
        [Range(0, double.MaxValue)] decimal CustomsDutyAmount,
        [Range(0, double.MaxValue)] decimal ImportVatAmount,
        [Range(0, double.MaxValue)] decimal SellingPrice, decimal? WholesalePrice, decimal? DiscountPrice,
        [Range(0, 100)] decimal VatPercent, [Range(0, double.MaxValue)] decimal MinStock,
        decimal? MaxStock, ProductStatus Status = ProductStatus.Active);

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] Guid? categoryId, [FromQuery] Guid? warehouseId,
        [FromQuery] string? stock, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var q = db.Products.Where(x => x.DeletedAt == null).Include(x => x.Category).Include(x => x.Stocks).AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            q = q.Where(x => x.Name.ToLower().Contains(term) || x.Sku.ToLower().Contains(term) || x.Barcode.Contains(term));
        }
        if (categoryId.HasValue) q = q.Where(x => x.CategoryId == categoryId);
        if (warehouseId.HasValue) q = q.Where(x => x.Stocks.Any(s => s.WarehouseId == warehouseId));
        if (stock == "low") q = q.Where(x => x.Stocks.Sum(s => s.Quantity) <= x.MinStock);
        if (stock == "out") q = q.Where(x => x.Stocks.Sum(s => s.Quantity) <= 0);
        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(x => x.Name).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new { x.Id, x.Name, x.Sku, x.Barcode, category = x.Category.Name, x.CategoryId, x.Brand, x.Unit, x.PurchasePrice, x.CustomsDutyAmount, x.ImportVatAmount, landedCost = x.PurchasePrice + x.CustomsDutyAmount + x.ImportVatAmount, x.SellingPrice, x.VatPercent, x.MinStock, x.Status, currentStock = x.Stocks.Sum(s => s.Quantity), reservedStock = x.Stocks.Sum(s => s.Reserved), availableStock = x.Stocks.Sum(s => s.Quantity - s.Reserved), x.CreatedAt, x.UpdatedAt }).ToListAsync(ct);
        return Ok(new { items, total, page, pageSize, pages = (int)Math.Ceiling(total / (double)pageSize) });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var item = await db.Products.AsNoTracking().Where(x => x.DeletedAt == null).Include(x => x.Category).Include(x => x.Subcategory).Include(x => x.Images).Include(x => x.Documents).Include(x => x.Stocks).ThenInclude(x => x.Warehouse).SingleOrDefaultAsync(x => x.Id == id, ct);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpGet("barcode/{barcode}")]
    public async Task<IActionResult> ByBarcode(string barcode, [FromQuery] Guid? warehouseId, CancellationToken ct)
    {
        var item = await db.Products.AsNoTracking().Where(x => x.DeletedAt == null && x.Barcode == barcode)
            .Include(x => x.Category).Include(x => x.Stocks)
            .Select(x => new
            {
                x.Id, x.Name, x.Sku, x.Barcode, category = x.Category.Name, x.Unit,
                x.SellingPrice, x.DiscountPrice, x.VatPercent, x.Status,
                currentStock = x.Stocks.Where(s => !warehouseId.HasValue || s.WarehouseId == warehouseId).Sum(s => s.Quantity),
                reservedStock = x.Stocks.Where(s => !warehouseId.HasValue || s.WarehouseId == warehouseId).Sum(s => s.Reserved),
                availableStock = x.Stocks.Where(s => !warehouseId.HasValue || s.WarehouseId == warehouseId).Sum(s => s.Quantity - s.Reserved)
            }).SingleOrDefaultAsync(ct);
        return item is null ? NotFound(new { error = "Nuk u gjet produkt me këtë barkod." }) : Ok(item);
    }

    [HttpPost, Authorize(Roles = "Super Admin,Admin,Manager")]
    public async Task<IActionResult> Create(ProductRequest request, CancellationToken ct)
    {
        var product = Map(new Product(), request);
        product.Sku = string.IsNullOrWhiteSpace(request.Sku) ? await NextSku(request.Name, ct) : request.Sku.Trim().ToUpperInvariant();
        product.Barcode = string.IsNullOrWhiteSpace(request.Barcode) ? GenerateEan13() : request.Barcode.Trim();
        db.Products.Add(product);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(CurrentUser.Id(User), "CREATE", "Product", product.Id, newValue: new { product.Name, product.Sku, product.Barcode });
        return CreatedAtAction(nameof(Get), new { id = product.Id }, product);
    }

    [HttpPut("{id:guid}"), Authorize(Roles = "Super Admin,Admin,Manager")]
    public async Task<IActionResult> Update(Guid id, ProductRequest request, CancellationToken ct)
    {
        var product = await db.Products.FindAsync([id], ct) ?? throw new KeyNotFoundException();
        var old = new { product.Name, product.Sku, product.SellingPrice, product.Status };
        Map(product, request);
        product.Sku = string.IsNullOrWhiteSpace(request.Sku) ? product.Sku : request.Sku.Trim().ToUpperInvariant();
        product.Barcode = string.IsNullOrWhiteSpace(request.Barcode) ? product.Barcode : request.Barcode.Trim();
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(CurrentUser.Id(User), "UPDATE", "Product", product.Id, old, new { product.Name, product.Sku, product.SellingPrice, product.Status });
        return Ok(product);
    }

    [HttpDelete("{id:guid}"), Authorize(Roles = "Super Admin,Admin")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var product = await db.Products.FindAsync([id], ct) ?? throw new KeyNotFoundException();
        if (await db.InvoiceItems.AnyAsync(x => x.ProductId == id, ct)) throw new InvalidOperationException("Produkti ka histori shitjesh dhe nuk mund të fshihet. Çaktivizojeni në vend të fshirjes.");
        product.DeletedAt = DateTime.UtcNow;
        product.Status = ProductStatus.Inactive;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(CurrentUser.Id(User), "DELETE", "Product", id, new { product.Name, product.Sku });
        return NoContent();
    }

    [HttpGet("{id:guid}/history")]
    public async Task<IActionResult> History(Guid id, CancellationToken ct) => Ok(new
    {
        stock = await db.StockMovements.Where(x => x.ProductId == id).Include(x => x.Warehouse).OrderByDescending(x => x.CreatedAt).Take(100).ToListAsync(ct),
        sales = await db.InvoiceItems.Where(x => x.ProductId == id).Include(x => x.Invoice).ThenInclude(x => x.Customer).OrderByDescending(x => x.CreatedAt).Take(100).ToListAsync(ct)
    });

    private static Product Map(Product p, ProductRequest r)
    {
        p.Name = r.Name.Trim(); p.CategoryId = r.CategoryId; p.SubcategoryId = r.SubcategoryId;
        p.Brand = r.Brand?.Trim(); p.Model = r.Model?.Trim(); p.Description = r.Description?.Trim(); p.Unit = r.Unit.Trim();
        p.PurchasePrice = r.PurchasePrice; p.CustomsDutyAmount = r.CustomsDutyAmount; p.ImportVatAmount = r.ImportVatAmount;
        p.SellingPrice = r.SellingPrice; p.WholesalePrice = r.WholesalePrice; p.DiscountPrice = r.DiscountPrice;
        p.VatPercent = r.VatPercent; p.MinStock = r.MinStock; p.MaxStock = r.MaxStock; p.Status = r.Status;
        return p;
    }

    private async Task<string> NextSku(string name, CancellationToken ct)
    {
        var prefix = string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(3).Select(x => char.ToUpperInvariant(x[0])));
        prefix = string.IsNullOrWhiteSpace(prefix) ? "PRD" : prefix;
        var count = await db.Products.CountAsync(ct) + 1;
        return $"{prefix}-{count:00000}";
    }

    private static string GenerateEan13()
    {
        var first12 = $"383{Random.Shared.NextInt64(100000000, 999999999):000000000}";
        var sum = first12.Select((c, i) => (c - '0') * (i % 2 == 0 ? 1 : 3)).Sum();
        return first12 + ((10 - sum % 10) % 10);
    }
}
