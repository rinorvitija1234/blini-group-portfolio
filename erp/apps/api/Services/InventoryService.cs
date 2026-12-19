using System.Data;
using BliniGroup.Api.Data;
using BliniGroup.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BliniGroup.Api.Services;

public sealed class InventoryService(AppDbContext db)
{
    public async Task AdjustAsync(Guid productId, Guid warehouseId, decimal quantity, MovementType type,
        Guid userId, string? referenceNumber = null, Guid? referenceId = null, string? notes = null,
        bool allowNegative = false, CancellationToken ct = default)
    {
        var ownsTransaction = db.Database.CurrentTransaction is null;
        await using var transaction = ownsTransaction ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var stock = await db.Stocks.SingleOrDefaultAsync(x => x.ProductId == productId && x.WarehouseId == warehouseId, ct);
        if (stock is null)
        {
            stock = new Stock { ProductId = productId, WarehouseId = warehouseId };
            db.Stocks.Add(stock);
        }

        var delta = type switch
        {
            MovementType.Purchase or MovementType.Return or MovementType.TransferIn => Math.Abs(quantity),
            MovementType.Sale or MovementType.Damage or MovementType.Loss or MovementType.TransferOut => -Math.Abs(quantity),
            _ => quantity
        };
        if (delta < 0) BusinessRules.EnsureStockAvailable(stock.Quantity, 0, Math.Abs(delta), allowNegative);
        stock.Quantity += delta;
        db.StockMovements.Add(new StockMovement
        {
            ProductId = productId, WarehouseId = warehouseId, Quantity = delta, Type = type,
            ReferenceNumber = referenceNumber, ReferenceId = referenceId, ReferenceType = referenceId is null ? null : "document",
            BalanceAfter = stock.Quantity, UserId = userId, Notes = notes
        });
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }

    public async Task ReserveAsync(Guid productId, Guid warehouseId, decimal quantity, Guid userId, Guid orderId, CancellationToken ct = default)
    {
        var ownsTransaction = db.Database.CurrentTransaction is null;
        await using var transaction = ownsTransaction ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var stock = await db.Stocks.SingleOrDefaultAsync(x => x.ProductId == productId && x.WarehouseId == warehouseId, ct)
            ?? throw new InvalidOperationException("Produkti nuk ka stok në këtë magazinë.");
        BusinessRules.EnsureStockAvailable(stock.Quantity, stock.Reserved, quantity, false);
        stock.Reserved += quantity;
        db.StockMovements.Add(new StockMovement { ProductId = productId, WarehouseId = warehouseId, Quantity = quantity, Type = MovementType.Reservation, ReferenceId = orderId, ReferenceType = "sales_order", BalanceAfter = stock.Quantity, UserId = userId });
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }

    public async Task ConsumeReservedAsync(Guid productId, Guid warehouseId, decimal quantity, Guid userId, Guid invoiceId, string invoiceNumber, CancellationToken ct = default)
    {
        var ownsTransaction = db.Database.CurrentTransaction is null;
        await using var transaction = ownsTransaction ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var stock = await db.Stocks.SingleOrDefaultAsync(x => x.ProductId == productId && x.WarehouseId == warehouseId, ct)
            ?? throw new InvalidOperationException("Produkti nuk ka stok në këtë magazinë.");
        BusinessRules.EnsureStockAvailable(stock.Quantity, 0, quantity, false);
        stock.Quantity -= quantity;
        stock.Reserved = Math.Max(0, stock.Reserved - quantity);
        db.StockMovements.Add(new StockMovement { ProductId = productId, WarehouseId = warehouseId, Quantity = -quantity, Type = MovementType.Sale, ReferenceNumber = invoiceNumber, ReferenceId = invoiceId, ReferenceType = "invoice", BalanceAfter = stock.Quantity, UserId = userId, Notes = "Faturim nga stok i rezervuar" });
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }

    public async Task TransferAsync(Guid productId, Guid sourceWarehouseId, Guid destinationWarehouseId, decimal quantity, Guid userId, string? notes, CancellationToken ct = default)
    {
        if (sourceWarehouseId == destinationWarehouseId) throw new InvalidOperationException("Magazinat duhet të jenë të ndryshme.");
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var reference = $"TR-{DateTime.UtcNow:yyyyMMddHHmmss}";
        await AdjustAsync(productId, sourceWarehouseId, quantity, MovementType.TransferOut, userId, reference, notes: notes, ct: ct);
        await AdjustAsync(productId, destinationWarehouseId, quantity, MovementType.TransferIn, userId, reference, notes: notes, ct: ct);
        await transaction.CommitAsync(ct);
    }
}
