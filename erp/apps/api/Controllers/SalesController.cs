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

[ApiController, Authorize, Route("api")]
public sealed class SalesController(AppDbContext db, InventoryService inventory, AuditService audit, DocumentNumberService numbers) : ControllerBase
{
    public sealed record LineRequest(Guid ProductId, [Range(0.001, double.MaxValue)] decimal Quantity, [Range(0, double.MaxValue)] decimal UnitPrice, [Range(0, 100)] decimal DiscountPercent = 0, [Range(0, 100)] decimal VatPercent = 18);
    public sealed record SalesOrderRequest(Guid CustomerId, Guid WarehouseId, List<LineRequest> Items, string? Notes);
    public sealed record InvoiceRequest(Guid CustomerId, Guid WarehouseId, Guid? SalesOrderId, List<LineRequest> Items, DateTime? DueAt, string? PaymentMethod, string? Notes, bool Issue = true, [Range(0, double.MaxValue)] decimal PaidAmount = 0);
    public sealed record PaymentRequest([Range(0.01, double.MaxValue)] decimal Amount, [Required] string PaymentMethod, string? Reference, string? Notes);
    public sealed record CancelRequest([Required, MinLength(5)] string Reason);
    public sealed record QuotationRequest(Guid CustomerId, DateTime? ValidUntil, List<LineRequest> Items, string? Notes);
    public sealed record ReturnRequest([Required, MinLength(5)] string Reason, List<LineRequest> Items);

    [HttpGet("quotations")]
    public async Task<IActionResult> Quotations(CancellationToken ct) => Ok(await db.Quotations.AsNoTracking().Include(x => x.Customer).OrderByDescending(x => x.CreatedAt).Select(x => new { x.Id, x.Number, customer = x.Customer.Name, x.ValidUntil, x.Total, x.Status, x.CreatedAt }).ToListAsync(ct));

    [HttpPost("quotations"), Authorize(Roles = "Super Admin,Admin,Manager,Sales Agent")]
    public async Task<IActionResult> CreateQuotation(QuotationRequest request, CancellationToken ct)
    {
        if (request.Items.Count == 0) return BadRequest(new { error = "Shtoni të paktën një produkt." });
        var quote = new Quotation { Number = await numbers.NextAsync(DocumentNumberType.Quotation, ct), CustomerId = request.CustomerId, ValidUntil = request.ValidUntil, Notes = request.Notes };
        foreach (var line in request.Items)
        {
            var values = BusinessRules.CalculateLine(line.Quantity, line.UnitPrice, line.DiscountPercent, line.VatPercent);
            quote.Items.Add(new QuotationItem { ProductId = line.ProductId, Quantity = line.Quantity, UnitPrice = line.UnitPrice, DiscountPercent = line.DiscountPercent, VatPercent = line.VatPercent, Total = values.Total });
            quote.Subtotal += values.Subtotal; quote.Discount += values.Discount; quote.Vat += values.Vat; quote.Total += values.Total;
        }
        db.Quotations.Add(quote); await db.SaveChangesAsync(ct); await audit.WriteAsync(CurrentUser.Id(User), "CREATE", "Quotation", quote.Id, newValue: new { quote.Number, quote.Total });
        return Ok(new { quote.Id, quote.Number, quote.Total });
    }

    [HttpPost("quotations/{id:guid}/convert"), Authorize(Roles = "Super Admin,Admin,Manager,Sales Agent")]
    public async Task<IActionResult> ConvertQuotation(Guid id, [FromBody] Guid warehouseId, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var quote = await db.Quotations.Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new KeyNotFoundException();
        if (quote.Status == "CONVERTED") throw new InvalidOperationException("Oferta është konvertuar më herët.");
        var order = new SalesOrder { Number = await numbers.NextAsync(DocumentNumberType.SalesOrder, ct), CustomerId = quote.CustomerId, WarehouseId = warehouseId, SalesAgentId = CurrentUser.Id(User), Status = SalesStatus.Confirmed, Subtotal = quote.Subtotal, Discount = quote.Discount, Vat = quote.Vat, Total = quote.Total, Notes = $"Nga oferta {quote.Number}" };
        foreach (var item in quote.Items) order.Items.Add(new SalesOrderItem { ProductId = item.ProductId, Quantity = item.Quantity, UnitPrice = item.UnitPrice, DiscountPercent = item.DiscountPercent, VatPercent = item.VatPercent, Total = item.Total });
        db.SalesOrders.Add(order); quote.Status = "CONVERTED"; await db.SaveChangesAsync(ct);
        foreach (var item in order.Items) await inventory.ReserveAsync(item.ProductId, warehouseId, item.Quantity, CurrentUser.Id(User), order.Id, ct);
        await transaction.CommitAsync(ct);
        return Ok(new { order.Id, order.Number });
    }

    [HttpGet("sales-orders")]
    public async Task<IActionResult> Orders(CancellationToken ct) => Ok(await db.SalesOrders.AsNoTracking().Include(x => x.Customer).Include(x => x.Warehouse).Include(x => x.SalesAgent).OrderByDescending(x => x.CreatedAt).Select(x => new { x.Id, x.Number, customer = x.Customer.Name, warehouse = x.Warehouse.Name, salesAgent = x.SalesAgent.FirstName + " " + x.SalesAgent.LastName, x.Total, x.Status, x.PaymentStatus, x.DeliveryStatus, x.CreatedAt }).ToListAsync(ct));

    [HttpPost("sales-orders"), Authorize(Roles = "Super Admin,Admin,Manager,Sales Agent")]
    public async Task<IActionResult> CreateOrder(SalesOrderRequest request, CancellationToken ct)
    {
        if (request.Items.Count == 0) return BadRequest(new { error = "Shtoni të paktën një produkt." });
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var order = new SalesOrder { Number = await numbers.NextAsync(DocumentNumberType.SalesOrder, ct), CustomerId = request.CustomerId, WarehouseId = request.WarehouseId, SalesAgentId = CurrentUser.Id(User), Notes = request.Notes, Status = SalesStatus.Confirmed };
        foreach (var line in request.Items)
        {
            var net = line.Quantity * line.UnitPrice * (1 - line.DiscountPercent / 100); var total = net * (1 + line.VatPercent / 100);
            order.Items.Add(new SalesOrderItem { ProductId = line.ProductId, Quantity = line.Quantity, UnitPrice = line.UnitPrice, DiscountPercent = line.DiscountPercent, VatPercent = line.VatPercent, Total = total });
            order.Subtotal += line.Quantity * line.UnitPrice; order.Discount += line.Quantity * line.UnitPrice - net; order.Vat += total - net; order.Total += total;
        }
        db.SalesOrders.Add(order); await db.SaveChangesAsync(ct);
        foreach (var line in request.Items) await inventory.ReserveAsync(line.ProductId, request.WarehouseId, line.Quantity, CurrentUser.Id(User), order.Id, ct);
        await transaction.CommitAsync(ct);
        await audit.WriteAsync(CurrentUser.Id(User), "CREATE", "SalesOrder", order.Id, newValue: new { order.Number, order.Total });
        return Ok(new { order.Id, order.Number, order.Total });
    }

    [HttpGet("invoices")]
    public async Task<IActionResult> Invoices([FromQuery] string? status, [FromQuery] string? search, CancellationToken ct)
    {
        var q = db.Invoices.AsNoTracking().Include(x => x.Customer).Include(x => x.Warehouse).AsQueryable();
        if (Enum.TryParse<InvoiceStatus>(status, true, out var parsed)) q = q.Where(x => x.Status == parsed);
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(x => x.Number.ToLower().Contains(search.ToLower()) || x.Customer.Name.ToLower().Contains(search.ToLower()));
        return Ok(await q.OrderByDescending(x => x.CreatedAt).Select(x => new { x.Id, x.Number, x.Type, customer = x.Customer.Name, warehouse = x.Warehouse.Name, x.Subtotal, x.Vat, x.Total, x.PaidAmount, remaining = x.Total - x.PaidAmount, x.Status, x.IssuedAt, x.DueAt, x.PaymentMethod, x.CreatedAt }).ToListAsync(ct));
    }

    [HttpGet("invoices/{id:guid}")]
    public async Task<IActionResult> Invoice(Guid id, CancellationToken ct)
    {
        var invoice = await db.Invoices.AsNoTracking().Include(x => x.Customer).Include(x => x.Warehouse).Include(x => x.Items).ThenInclude(x => x.Product).Include(x => x.Payments).SingleOrDefaultAsync(x => x.Id == id, ct);
        return invoice is null ? NotFound() : Ok(invoice);
    }

    [HttpPost("invoices"), Authorize(Roles = "Super Admin,Admin,Manager,Sales Agent,Finance User")]
    public async Task<IActionResult> CreateInvoice(InvoiceRequest request, CancellationToken ct)
    {
        if (request.Items.Count == 0) return BadRequest(new { error = "Shtoni të paktën një produkt." });
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var invoice = new Invoice { Number = await numbers.NextAsync(DocumentNumberType.Invoice, ct), CustomerId = request.CustomerId, WarehouseId = request.WarehouseId, SalesOrderId = request.SalesOrderId, DueAt = request.DueAt, PaymentMethod = request.PaymentMethod, Notes = request.Notes, Status = request.Issue ? InvoiceStatus.Issued : InvoiceStatus.Draft, IssuedAt = request.Issue ? DateTime.UtcNow : null };
        foreach (var line in request.Items)
        {
            var net = line.Quantity * line.UnitPrice * (1 - line.DiscountPercent / 100); var total = net * (1 + line.VatPercent / 100);
            invoice.Items.Add(new InvoiceItem { ProductId = line.ProductId, Quantity = line.Quantity, UnitPrice = line.UnitPrice, DiscountPercent = line.DiscountPercent, VatPercent = line.VatPercent, Total = total });
            invoice.Subtotal += line.Quantity * line.UnitPrice; invoice.Discount += line.Quantity * line.UnitPrice - net; invoice.Vat += total - net; invoice.Total += total;
        }
        if (request.Issue)
        {
            var stocks = await db.Stocks.Where(s => s.WarehouseId == request.WarehouseId && request.Items.Select(i => i.ProductId).Contains(s.ProductId)).ToListAsync(ct);
            foreach (var line in request.Items) if (!User.IsInRole("Super Admin") && (stocks.SingleOrDefault(s => s.ProductId == line.ProductId)?.Quantity ?? 0) < line.Quantity) throw new InvalidOperationException("Stoku nuk mjafton për faturimin.");
        }
        db.Invoices.Add(invoice); await db.SaveChangesAsync(ct);
        if (request.Issue) foreach (var line in request.Items)
        {
            if (request.SalesOrderId.HasValue) await inventory.ConsumeReservedAsync(line.ProductId, request.WarehouseId, line.Quantity, CurrentUser.Id(User), invoice.Id, invoice.Number, ct);
            else await inventory.AdjustAsync(line.ProductId, request.WarehouseId, line.Quantity, MovementType.Sale, CurrentUser.Id(User), invoice.Number, invoice.Id, "Faturë shitjeje", User.IsInRole("Super Admin"), ct);
        }
        if (request.PaidAmount > invoice.Total) throw new InvalidOperationException("Pagesa tejkalon totalin e faturës.");
        if (request.PaidAmount > 0)
        {
            invoice.PaidAmount = request.PaidAmount;
            invoice.Status = request.PaidAmount == invoice.Total ? InvoiceStatus.Paid : InvoiceStatus.PartiallyPaid;
            db.Payments.Add(new Payment { InvoiceId = invoice.Id, CustomerId = invoice.CustomerId, Amount = request.PaidAmount, PaymentMethod = request.PaymentMethod ?? "Cash", Notes = "Pagesë fillestare në faturë" });
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
        await audit.WriteAsync(CurrentUser.Id(User), "CREATE", "Invoice", invoice.Id, newValue: new { invoice.Number, invoice.Total, invoice.Status });
        return Ok(new { invoice.Id, invoice.Number, invoice.Total, invoice.Status });
    }

    [HttpPost("invoices/{id:guid}/cancel"), Authorize(Roles = "Super Admin,Admin,Finance User")]
    public async Task<IActionResult> Cancel(Guid id, CancelRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var invoice = await db.Invoices.Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new KeyNotFoundException();
        if (invoice.Status == InvoiceStatus.Cancelled) throw new InvalidOperationException("Fatura është anuluar më herët.");
        if (invoice.Status != InvoiceStatus.Draft) foreach (var item in invoice.Items) await inventory.AdjustAsync(item.ProductId, invoice.WarehouseId, item.Quantity, MovementType.Return, CurrentUser.Id(User), invoice.Number, invoice.Id, "Rikthim stoku nga anulimi", ct: ct);
        invoice.Status = InvoiceStatus.Cancelled; invoice.CancelReason = request.Reason; invoice.CancelledAt = DateTime.UtcNow; await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct);
        await audit.WriteAsync(CurrentUser.Id(User), "CANCEL", "Invoice", id, newValue: new { request.Reason }); return NoContent();
    }

    [HttpPost("invoices/{id:guid}/payments"), Authorize(Roles = "Super Admin,Admin,Finance User,Sales Agent")]
    public async Task<IActionResult> AddPayment(Guid id, PaymentRequest request, CancellationToken ct)
    {
        var invoice = await db.Invoices.FindAsync([id], ct) ?? throw new KeyNotFoundException();
        if (invoice.Status == InvoiceStatus.Cancelled) throw new InvalidOperationException("Nuk mund të paguhet një faturë e anuluar.");
        if (invoice.PaidAmount + request.Amount > invoice.Total) throw new InvalidOperationException("Pagesa tejkalon shumën e mbetur.");
        db.Payments.Add(new Payment { InvoiceId = id, CustomerId = invoice.CustomerId, Amount = request.Amount, PaymentMethod = request.PaymentMethod, Reference = request.Reference, Notes = request.Notes });
        invoice.PaidAmount += request.Amount; invoice.Status = invoice.PaidAmount == invoice.Total ? InvoiceStatus.Paid : InvoiceStatus.PartiallyPaid;
        await db.SaveChangesAsync(ct); await audit.WriteAsync(CurrentUser.Id(User), "PAYMENT_ADDED", "Invoice", id, newValue: new { request.Amount, invoice.PaidAmount }); return Ok(new { invoice.PaidAmount, remaining = invoice.Total - invoice.PaidAmount, invoice.Status });
    }

    [HttpGet("returns")]
    public async Task<IActionResult> Returns(CancellationToken ct) => Ok(await db.Returns.AsNoTracking().Include(x => x.Invoice).OrderByDescending(x => x.CreatedAt).Select(x => new { x.Id, x.Number, x.Type, invoice = x.Invoice == null ? null : x.Invoice.Number, x.Reason, x.Total, x.Status, x.CreatedAt }).ToListAsync(ct));

    [HttpPost("invoices/{id:guid}/returns"), Authorize(Roles = "Super Admin,Admin,Manager,Sales Agent")]
    public async Task<IActionResult> CreateReturn(Guid id, ReturnRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var invoice = await db.Invoices.Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new KeyNotFoundException();
        if (invoice.Status == InvoiceStatus.Cancelled) throw new InvalidOperationException("Fatura është e anuluar.");
        var result = new GoodsReturn { Number = await numbers.NextAsync(DocumentNumberType.Return, ct), Type = "SALES", InvoiceId = id, Reason = request.Reason, Status = "COMPLETED" };
        foreach (var line in request.Items)
        {
            var sold = invoice.Items.Where(x => x.ProductId == line.ProductId).Sum(x => x.Quantity);
            if (line.Quantity > sold) throw new InvalidOperationException("Sasia e kthyer tejkalon sasinë e faturuar.");
            var total = line.Quantity * line.UnitPrice; result.Items.Add(new ReturnItem { ProductId = line.ProductId, Quantity = line.Quantity, UnitPrice = line.UnitPrice, Total = total }); result.Total += total;
        }
        db.Returns.Add(result); await db.SaveChangesAsync(ct);
        foreach (var item in result.Items) await inventory.AdjustAsync(item.ProductId, invoice.WarehouseId, item.Quantity, MovementType.Return, CurrentUser.Id(User), result.Number, result.Id, result.Reason, ct: ct);
        await transaction.CommitAsync(ct);
        await audit.WriteAsync(CurrentUser.Id(User), "RETURN", "Invoice", id, newValue: new { result.Number, result.Total }); return Ok(new { result.Id, result.Number, result.Total });
    }

}
