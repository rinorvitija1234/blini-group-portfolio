using System.Data;
using BliniGroup.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace BliniGroup.Api.Services;

public enum DocumentNumberType { Invoice, SalesOrder, Quotation, Return, Purchase }

public sealed class DocumentNumberService(AppDbContext db)
{
    private static readonly IReadOnlyDictionary<DocumentNumberType, (string Sequence, string Prefix)> Map =
        new Dictionary<DocumentNumberType, (string, string)>
        {
            [DocumentNumberType.Invoice] = ("invoice_number_seq", "INV"),
            [DocumentNumberType.SalesOrder] = ("sales_order_number_seq", "SO"),
            [DocumentNumberType.Quotation] = ("quotation_number_seq", "QUO"),
            [DocumentNumberType.Return] = ("return_number_seq", "RET"),
            [DocumentNumberType.Purchase] = ("purchase_number_seq", "PO")
        };

    public async Task<string> NextAsync(DocumentNumberType type, CancellationToken ct = default)
    {
        var definition = Map[type];
        var connection = db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open) await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT nextval('\"{definition.Sequence}\"')";
        if (db.Database.CurrentTransaction is { } transaction)
            command.Transaction = transaction.GetDbTransaction();
        var result = await command.ExecuteScalarAsync(ct) ?? throw new InvalidOperationException("Nuk u gjenerua numri i dokumentit.");
        return $"{definition.Prefix}-{DateTime.UtcNow:yyyy}-{Convert.ToInt64(result):000000}";
    }
}
