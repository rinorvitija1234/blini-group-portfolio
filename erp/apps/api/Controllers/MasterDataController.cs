using BliniGroup.Api.Data;
using BliniGroup.Api.Domain;
using BliniGroup.Api.Security;
using BliniGroup.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BliniGroup.Api.Controllers;

[ApiController, Authorize, Route("api")]
public sealed class MasterDataController(AppDbContext db, AuditService audit) : ControllerBase
{
    [HttpGet("categories")]
    public async Task<IActionResult> Categories(CancellationToken ct) => Ok(await db.Categories.Include(x => x.Subcategories).OrderBy(x => x.Name).ToListAsync(ct));

    [HttpPost("categories"), Authorize(Roles = "Super Admin,Admin,Manager")]
    public async Task<IActionResult> AddCategory(Category request, CancellationToken ct)
    {
        request.Id = Guid.NewGuid(); request.Name = request.Name.Trim(); db.Categories.Add(request); await db.SaveChangesAsync(ct);
        await audit.WriteAsync(CurrentUser.Id(User), "CREATE", "Category", request.Id, newValue: request);
        return Ok(request);
    }

    [HttpPut("categories/{id:guid}"), Authorize(Roles = "Super Admin,Admin,Manager")]
    public async Task<IActionResult> UpdateCategory(Guid id, Category request, CancellationToken ct)
    {
        var item = await db.Categories.FindAsync([id], ct) ?? throw new KeyNotFoundException();
        item.Name = request.Name.Trim(); item.Description = request.Description; item.ImageUrl = request.ImageUrl; item.Status = request.Status;
        await db.SaveChangesAsync(ct); await audit.WriteAsync(CurrentUser.Id(User), "UPDATE", "Category", id, newValue: item); return Ok(item);
    }

    [HttpDelete("categories/{id:guid}"), Authorize(Roles = "Super Admin,Admin")]
    public async Task<IActionResult> DeleteCategory(Guid id, CancellationToken ct)
    {
        if (await db.Products.AnyAsync(x => x.CategoryId == id, ct)) throw new InvalidOperationException("Kategoria ka produkte dhe nuk mund të fshihet.");
        var item = await db.Categories.FindAsync([id], ct) ?? throw new KeyNotFoundException(); db.Remove(item); await db.SaveChangesAsync(ct); return NoContent();
    }

    [HttpGet("warehouses")]
    public async Task<IActionResult> Warehouses(CancellationToken ct) => Ok(await db.Warehouses.Include(x => x.Stocks).ThenInclude(x => x.Product).Select(x => new { x.Id, x.Name, x.Address, x.ManagerName, x.Phone, x.Capacity, x.Status, totalProducts = x.Stocks.Count, totalStockValue = x.Stocks.Sum(s => s.Quantity * s.Product.PurchasePrice), x.CreatedAt }).OrderBy(x => x.Name).ToListAsync(ct));

    [HttpPost("warehouses"), Authorize(Roles = "Super Admin,Admin")]
    public async Task<IActionResult> AddWarehouse(Warehouse request, CancellationToken ct) { request.Id = Guid.NewGuid(); db.Add(request); await db.SaveChangesAsync(ct); return Ok(request); }

    [HttpPut("warehouses/{id:guid}"), Authorize(Roles = "Super Admin,Admin")]
    public async Task<IActionResult> UpdateWarehouse(Guid id, Warehouse request, CancellationToken ct)
    {
        var item = await db.Warehouses.FindAsync([id], ct) ?? throw new KeyNotFoundException();
        item.Name = request.Name; item.Address = request.Address; item.ManagerName = request.ManagerName; item.Phone = request.Phone; item.Capacity = request.Capacity; item.Status = request.Status;
        await db.SaveChangesAsync(ct); return Ok(item);
    }

    [HttpGet("suppliers")]
    public async Task<IActionResult> Suppliers([FromQuery] string? search, CancellationToken ct)
    {
        var q = db.Suppliers.AsNoTracking(); if (!string.IsNullOrWhiteSpace(search)) q = q.Where(x => x.Name.ToLower().Contains(search.ToLower()));
        return Ok(await q.OrderBy(x => x.Name).ToListAsync(ct));
    }
    [HttpPost("suppliers"), Authorize(Roles = "Super Admin,Admin,Manager")]
    public async Task<IActionResult> AddSupplier(Supplier request, CancellationToken ct) { request.Id = Guid.NewGuid(); db.Add(request); await db.SaveChangesAsync(ct); return Ok(request); }
    [HttpPut("suppliers/{id:guid}"), Authorize(Roles = "Super Admin,Admin,Manager")]
    public async Task<IActionResult> UpdateSupplier(Guid id, Supplier request, CancellationToken ct) { var x = await db.Suppliers.FindAsync([id], ct) ?? throw new KeyNotFoundException(); db.Entry(x).CurrentValues.SetValues(request); x.Id = id; await db.SaveChangesAsync(ct); return Ok(x); }
    [HttpDelete("suppliers/{id:guid}"), Authorize(Roles = "Super Admin,Admin")]
    public async Task<IActionResult> DeleteSupplier(Guid id, CancellationToken ct) { if (await db.Purchases.AnyAsync(x => x.SupplierId == id, ct)) throw new InvalidOperationException("Furnitori ka histori blerjesh."); var x = await db.Suppliers.FindAsync([id], ct) ?? throw new KeyNotFoundException(); db.Remove(x); await db.SaveChangesAsync(ct); return NoContent(); }

    [HttpGet("customers")]
    public async Task<IActionResult> Customers([FromQuery] string? search, CancellationToken ct)
    {
        var q = db.Customers.AsNoTracking(); if (!string.IsNullOrWhiteSpace(search)) q = q.Where(x => x.Name.ToLower().Contains(search.ToLower()) || (x.Phone ?? "").Contains(search));
        return Ok(await q.Select(x => new { x.Id, x.Name, x.Type, x.BusinessNumber, x.VatNumber, x.Phone, x.Email, x.Address, x.City, x.Country, x.CreditLimit, x.PaymentTerms, x.Status, debt = db.Invoices.Where(i => i.CustomerId == x.Id && i.Status != InvoiceStatus.Cancelled).Sum(i => (decimal?)(i.Total - i.PaidAmount)) ?? 0, x.CreatedAt }).OrderBy(x => x.Name).ToListAsync(ct));
    }
    [HttpPost("customers"), Authorize(Roles = "Super Admin,Admin,Manager,Sales Agent")]
    public async Task<IActionResult> AddCustomer(Customer request, CancellationToken ct) { request.Id = Guid.NewGuid(); db.Add(request); await db.SaveChangesAsync(ct); return Ok(request); }
    [HttpPut("customers/{id:guid}"), Authorize(Roles = "Super Admin,Admin,Manager,Sales Agent")]
    public async Task<IActionResult> UpdateCustomer(Guid id, Customer request, CancellationToken ct) { var x = await db.Customers.FindAsync([id], ct) ?? throw new KeyNotFoundException(); db.Entry(x).CurrentValues.SetValues(request); x.Id = id; await db.SaveChangesAsync(ct); return Ok(x); }
    [HttpDelete("customers/{id:guid}"), Authorize(Roles = "Super Admin,Admin")]
    public async Task<IActionResult> DeleteCustomer(Guid id, CancellationToken ct) { if (await db.Invoices.AnyAsync(x => x.CustomerId == id, ct)) throw new InvalidOperationException("Klienti ka histori faturash."); var x = await db.Customers.FindAsync([id], ct) ?? throw new KeyNotFoundException(); db.Remove(x); await db.SaveChangesAsync(ct); return NoContent(); }
}
