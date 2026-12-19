using BliniGroup.Api.Domain;
using Xunit;

namespace BliniGroup.Api.Tests;

public sealed class BusinessRulesTests
{
    [Fact]
    public void Stock_cannot_go_below_available_quantity()
    {
        var error = Assert.Throws<InvalidOperationException>(() => BusinessRules.EnsureStockAvailable(10, 3, 8, false));
        Assert.Contains("nuk mjafton", error.Message);
    }

    [Fact]
    public void Super_admin_override_can_allow_negative_stock() =>
        BusinessRules.EnsureStockAvailable(2, 0, 5, true);

    [Fact]
    public void Invoice_line_calculates_discount_and_vat()
    {
        var result = BusinessRules.CalculateLine(10, 100, 5, 18);
        Assert.Equal(1000, result.Subtotal);
        Assert.Equal(50, result.Discount);
        Assert.Equal(171, result.Vat);
        Assert.Equal(1121, result.Total);
    }
}
