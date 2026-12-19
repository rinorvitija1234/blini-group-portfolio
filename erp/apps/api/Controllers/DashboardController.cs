using BliniGroup.Api.Data;
using BliniGroup.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BliniGroup.Api.Controllers;

[ApiController, Authorize, Route("api/dashboard")]
public sealed class DashboardController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var today = DateTime.UtcNow.Date;
        var month = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var totalProducts = await db.Products.CountAsync(x => x.Status == ProductStatus.Active && x.DeletedAt == null, ct);
        var stockValue = await db.Stocks.SumAsync(x => x.Quantity * x.Product.PurchasePrice, ct);
        var salesToday = await db.Invoices.Where(x => x.Status != InvoiceStatus.Cancelled && x.IssuedAt >= today).SumAsync(x => x.Total, ct);
        var salesMonth = await db.Invoices.Where(x => x.Status != InvoiceStatus.Cancelled && x.IssuedAt >= month).SumAsync(x => x.Total, ct);
        var unpaid = await db.Invoices.Where(x => x.Status != InvoiceStatus.Cancelled && x.Status != InvoiceStatus.Paid).SumAsync(x => x.Total - x.PaidAmount, ct);
        var lowStock = await db.Products.Select(x => new { x.Id, x.Name, x.Sku, x.MinStock, quantity = x.Stocks.Sum(s => s.Quantity), reserved = x.Stocks.Sum(s => s.Reserved) }).Where(x => x.quantity <= x.MinStock).OrderBy(x => x.quantity).Take(8).ToListAsync(ct);
        var recentSales = await db.Invoices.Include(x => x.Customer).OrderByDescending(x => x.CreatedAt).Take(6).Select(x => new { x.Id, x.Number, customer = x.Customer.Name, x.Total, x.PaidAmount, x.Status, date = x.IssuedAt ?? x.CreatedAt }).ToListAsync(ct);
        var movements = await db.StockMovements.Include(x => x.Product).Include(x => x.Warehouse).OrderByDescending(x => x.CreatedAt).Take(6).Select(x => new { x.Id, product = x.Product.Name, warehouse = x.Warehouse.Name, x.Quantity, x.Type, x.CreatedAt }).ToListAsync(ct);
        var warehouses = await db.Warehouses.Select(x => new { x.Id, x.Name, x.Capacity, productCount = x.Stocks.Count, stockValue = x.Stocks.Sum(s => s.Quantity * s.Product.PurchasePrice) }).ToListAsync(ct);
        var salesChart = await db.Invoices.Where(x => x.Status != InvoiceStatus.Cancelled && x.IssuedAt >= today.AddDays(-6)).GroupBy(x => x.IssuedAt!.Value.Date).Select(g => new { date = g.Key, sales = g.Sum(x => x.Total) }).OrderBy(x => x.date).ToListAsync(ct);
        var topCustomers = await db.Customers.Select(c => new { c.Id, c.Name, total = db.Invoices.Where(i => i.CustomerId == c.Id && i.Status != InvoiceStatus.Cancelled).Sum(i => (decimal?)i.Total) ?? 0 }).OrderByDescending(x => x.total).Take(5).ToListAsync(ct);
        return Ok(new { totalProducts, stockValue, salesToday, salesMonth, unpaid, lowStock, recentSales, movements, warehouses, salesChart, topCustomers });
    }
}
