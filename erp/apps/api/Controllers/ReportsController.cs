using BliniGroup.Api.Data;
using BliniGroup.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BliniGroup.Api.Controllers;

[ApiController, Authorize, Route("api/reports")]
public sealed class ReportsController(AppDbContext db) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> Summary([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] Guid? warehouseId, CancellationToken ct)
    {
        var start = from?.ToUniversalTime() ?? DateTime.UtcNow.AddMonths(-1); var end = to?.ToUniversalTime() ?? DateTime.UtcNow;
        var invoices = db.Invoices.Where(x => x.Status != InvoiceStatus.Cancelled && x.IssuedAt >= start && x.IssuedAt <= end);
        if (warehouseId.HasValue) invoices = invoices.Where(x => x.WarehouseId == warehouseId);
        var sales = await invoices.SumAsync(x => (decimal?)x.Total, ct) ?? 0; var vat = await invoices.SumAsync(x => (decimal?)x.Vat, ct) ?? 0; var paid = await invoices.SumAsync(x => (decimal?)x.PaidAmount, ct) ?? 0;
        var cost = await db.InvoiceItems.Where(x => invoices.Select(i => i.Id).Contains(x.InvoiceId)).SumAsync(x => (decimal?)(x.Quantity * x.Product.PurchasePrice), ct) ?? 0;
        var expenses = await db.Expenses.Where(x => x.Date >= start && x.Date <= end).SumAsync(x => (decimal?)x.Amount, ct) ?? 0;
        var daily = await invoices.GroupBy(x => x.IssuedAt!.Value.Date).Select(g => new { date = g.Key, sales = g.Sum(x => x.Total), paid = g.Sum(x => x.PaidAmount) }).OrderBy(x => x.date).ToListAsync(ct);
        var bestProducts = await db.InvoiceItems.Where(x => invoices.Select(i => i.Id).Contains(x.InvoiceId)).GroupBy(x => new { x.ProductId, x.Product.Name, x.Product.Sku }).Select(g => new { g.Key.ProductId, g.Key.Name, g.Key.Sku, quantity = g.Sum(x => x.Quantity), sales = g.Sum(x => x.Total) }).OrderByDescending(x => x.sales).Take(10).ToListAsync(ct);
        return Ok(new { from = start, to = end, sales, vat, paid, unpaid = sales - paid, cost, expenses, grossProfit = sales - vat - cost, netProfit = sales - vat - cost - expenses, daily, bestProducts });
    }
}
