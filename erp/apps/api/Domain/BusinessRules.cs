namespace BliniGroup.Api.Domain;

public static class BusinessRules
{
    public static void EnsureStockAvailable(decimal quantity, decimal reserved, decimal requested, bool allowNegative)
    {
        if (requested <= 0) throw new ArgumentOutOfRangeException(nameof(requested), "Sasia duhet të jetë pozitive.");
        if (!allowNegative && quantity - reserved < requested)
            throw new InvalidOperationException("Stoku i disponueshëm nuk mjafton.");
    }

    public static (decimal Subtotal, decimal Discount, decimal Vat, decimal Total) CalculateLine(
        decimal quantity, decimal unitPrice, decimal discountPercent, decimal vatPercent)
    {
        if (quantity <= 0 || unitPrice < 0 || discountPercent is < 0 or > 100 || vatPercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Vlerat e artikullit nuk janë të vlefshme.");
        var subtotal = quantity * unitPrice;
        var discount = subtotal * discountPercent / 100;
        var net = subtotal - discount;
        var vat = net * vatPercent / 100;
        return (decimal.Round(subtotal, 2), decimal.Round(discount, 2), decimal.Round(vat, 2), decimal.Round(net + vat, 2));
    }
}
