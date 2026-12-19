using System.ComponentModel.DataAnnotations;
using BliniGroup.Api.Data;
using BliniGroup.Api.Domain;
using BliniGroup.Api.Security;
using BliniGroup.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BliniGroup.Api.Controllers;

[ApiController, Authorize, Route("api/stock")]
public sealed class StockController(AppDbContext db, InventoryService inventory) : ControllerBase
{
    public sealed record AdjustmentRequest(Guid ProductId, Guid WarehouseId, decimal Quantity, MovementType Type, string? ReferenceNumber, string? Notes);
    public sealed record TransferRequest(Guid ProductId, Guid SourceWarehouseId, Guid DestinationWarehouseId, [Range(0.001, double.MaxValue)] decimal Quantity, string? Notes);

    [HttpGet]
    public async Task<IActionResult> Stock([FromQuery] Guid? warehouseId, [FromQuery] string? search, CancellationToken ct)
    {
        var q = db.Stocks.AsNoTracking().Include(x => x.Product).Include(x => x.Warehouse).Include(x => x.Location).AsQueryable();
        if (warehouseId.HasValue) q = q.Where(x => x.WarehouseId == warehouseId);
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(x => x.Product.Name.ToLower().Contains(search.ToLower()) || x.Product.Sku.ToLower().Contains(search.ToLower()));
        return Ok(await q.OrderBy(x => x.Product.Name).Select(x => new { x.Id, x.ProductId, product = x.Product.Name, x.Product.Sku, x.WarehouseId, warehouse = x.Warehouse.Name, location = x.Location == null ? null : x.Location.Code, x.Quantity, x.Reserved, available = x.Quantity - x.Reserved, value = x.Quantity * x.Product.PurchasePrice, status = x.Quantity <= 0 ? "OUT" : x.Quantity <= x.Product.MinStock ? "LOW" : "OK" }).ToListAsync(ct));
    }

    [HttpGet("movements")]
    public async Task<IActionResult> Movements([FromQuery] Guid? warehouseId, [FromQuery] Guid? productId, [FromQuery] MovementType? type, [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int page = 1, CancellationToken ct = default)
    {
        var q = db.StockMovements.AsNoTracking().Include(x => x.Product).Include(x => x.Warehouse).Include(x => x.User).AsQueryable();
        if (warehouseId.HasValue) q = q.Where(x => x.WarehouseId == warehouseId); if (productId.HasValue) q = q.Where(x => x.ProductId == productId); if (type.HasValue) q = q.Where(x => x.Type == type); if (from.HasValue) q = q.Where(x => x.CreatedAt >= from); if (to.HasValue) q = q.Where(x => x.CreatedAt <= to);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(x => x.CreatedAt).Skip((Math.Max(page, 1) - 1) * 25).Take(25).Select(x => new { x.Id, product = x.Product.Name, x.Product.Sku, warehouse = x.Warehouse.Name, x.Quantity, x.Type, x.ReferenceNumber, user = x.User.FirstName + " " + x.User.LastName, x.Notes, x.BalanceAfter, x.CreatedAt }).ToListAsync(ct);
        return Ok(new { items, total, page, pageSize = 25 });
    }

    [HttpPost("adjust"), Authorize(Roles = "Super Admin,Admin,Warehouse Worker")]
    public async Task<IActionResult> Adjust(AdjustmentRequest request, CancellationToken ct)
    {
        if (request.Type is MovementType.Sale or MovementType.Purchase or MovementType.TransferIn or MovementType.TransferOut or MovementType.Reservation or MovementType.Release)
            return BadRequest(new { error = "Lloji i lëvizjes nuk lejohet për korrigjim manual." });
        await inventory.AdjustAsync(request.ProductId, request.WarehouseId, request.Quantity, request.Type, CurrentUser.Id(User), request.ReferenceNumber, notes: request.Notes, allowNegative: User.IsInRole("Super Admin"), ct: ct);
        return Ok(new { message = "Stoku u përditësua." });
    }

    [HttpPost("transfer"), Authorize(Roles = "Super Admin,Admin,Warehouse Worker")]
    public async Task<IActionResult> Transfer(TransferRequest request, CancellationToken ct)
    {
        await inventory.TransferAsync(request.ProductId, request.SourceWarehouseId, request.DestinationWarehouseId, request.Quantity, CurrentUser.Id(User), request.Notes, ct);
        return Ok(new { message = "Transferi u krye me sukses." });
    }
}
