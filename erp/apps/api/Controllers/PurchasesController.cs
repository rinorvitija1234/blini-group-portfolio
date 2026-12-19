using System.ComponentModel.DataAnnotations;
using BliniGroup.Api.Data;
using BliniGroup.Api.Domain;
using BliniGroup.Api.Security;
using BliniGroup.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace BliniGroup.Api.Controllers;

[ApiController, Authorize, Route("api/purchases")]
public sealed class PurchasesController(AppDbContext db, InventoryService inventory, AuditService audit, DocumentNumberService numbers) : ControllerBase
{
    public sealed record PurchaseLine(Guid ProductId, [Range(0.001, double.MaxValue)] decimal Quantity, [Range(0, double.MaxValue)] decimal UnitPrice, decimal DiscountPercent = 0, decimal VatPercent = 18);
    public sealed record PurchaseRequest(Guid SupplierId, Guid WarehouseId, DateTime? ExpectedDeliveryDate, List<PurchaseLine> Items, string? Notes);
    public sealed record ReceiveLine(Guid ItemId, [Range(0.001, double.MaxValue)] decimal Quantity);
    public sealed record ReceiveRequest(List<ReceiveLine> Items, string? Notes);

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await db.Purchases.AsNoTracking().Include(x => x.Supplier).Include(x => x.Warehouse).OrderByDescending(x => x.CreatedAt).Select(x => new { x.Id, x.Number, supplier = x.Supplier.Name, warehouse = x.Warehouse.Name, x.ExpectedDeliveryDate, x.Total, x.PaidAmount, balance = x.Total - x.PaidAmount, x.Status, x.CreatedAt }).ToListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) { var x = await db.Purchases.AsNoTracking().Include(x => x.Supplier).Include(x => x.Warehouse).Include(x => x.Items).ThenInclude(x => x.Product).Include(x => x.Payments).SingleOrDefaultAsync(x => x.Id == id, ct); return x is null ? NotFound() : Ok(x); }

    [HttpPost, Authorize(Roles = "Super Admin,Admin,Manager")]
    public async Task<IActionResult> Create(PurchaseRequest request, CancellationToken ct)
    {
        if (request.Items.Count == 0) return BadRequest(new { error = "Shtoni produkte në porosi." });
        var purchase = new Purchase { Number = await numbers.NextAsync(DocumentNumberType.Purchase, ct), SupplierId = request.SupplierId, WarehouseId = request.WarehouseId, ExpectedDeliveryDate = request.ExpectedDeliveryDate, Notes = request.Notes, Status = OrderStatus.Ordered };
        foreach (var line in request.Items) { var net = line.Quantity * line.UnitPrice * (1 - line.DiscountPercent / 100); var total = net * (1 + line.VatPercent / 100); purchase.Items.Add(new PurchaseItem { ProductId = line.ProductId, Quantity = line.Quantity, UnitPrice = line.UnitPrice, DiscountPercent = line.DiscountPercent, VatPercent = line.VatPercent, Total = total }); purchase.Subtotal += line.Quantity * line.UnitPrice; purchase.Discount += line.Quantity * line.UnitPrice - net; purchase.Vat += total - net; purchase.Total += total; }
        db.Add(purchase); await db.SaveChangesAsync(ct); await audit.WriteAsync(CurrentUser.Id(User), "CREATE", "Purchase", purchase.Id, newValue: new { purchase.Number, purchase.Total }); return Ok(new { purchase.Id, purchase.Number, purchase.Total });
    }

    [HttpPost("{id:guid}/receive"), Authorize(Roles = "Super Admin,Admin,Warehouse Worker")]
    public async Task<IActionResult> Receive(Guid id, ReceiveRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var purchase = await db.Purchases.Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new KeyNotFoundException();
        if (purchase.Status == OrderStatus.Cancelled) throw new InvalidOperationException("Porosia është anuluar.");
        foreach (var receive in request.Items)
        {
            var item = purchase.Items.SingleOrDefault(x => x.Id == receive.ItemId) ?? throw new KeyNotFoundException("Artikulli nuk u gjet.");
            if (item.ReceivedQuantity + receive.Quantity > item.Quantity) throw new InvalidOperationException("Sasia e pranuar tejkalon porosinë.");
            item.ReceivedQuantity += receive.Quantity;
            await inventory.AdjustAsync(item.ProductId, purchase.WarehouseId, receive.Quantity, MovementType.Purchase, CurrentUser.Id(User), purchase.Number, purchase.Id, request.Notes, ct: ct);
        }
        purchase.Status = purchase.Items.All(x => x.ReceivedQuantity == x.Quantity) ? OrderStatus.Received : OrderStatus.PartiallyReceived;
        await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct); await audit.WriteAsync(CurrentUser.Id(User), "RECEIVE", "Purchase", id, newValue: request); return Ok(new { purchase.Status });
    }
}
