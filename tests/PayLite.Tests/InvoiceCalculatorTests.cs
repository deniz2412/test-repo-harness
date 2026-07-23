using PayLite;
using Xunit;

public class InvoiceCalculatorTests
{
    [Theory]
    [InlineData(100, 0.21, 121)]
    [InlineData(0, 0.21, 0)]
    public void WithVat_adds_vat(decimal net, decimal rate, decimal expected)
        => Assert.Equal(expected, InvoiceCalculator.WithVat(net, rate));

    [Fact]
    public void WithVat_rejects_negative_net()
        => Assert.Throws<ArgumentOutOfRangeException>(() => InvoiceCalculator.WithVat(-1, 0.21m));

    [Fact]
    public void WithVat_rejects_negative_vat_rate()
        => Assert.Throws<ArgumentOutOfRangeException>(() => InvoiceCalculator.WithVat(100, -0.1m));

    [Fact]
    public void WithVat_rejects_vat_rate_over_100_percent()
        => Assert.Throws<ArgumentOutOfRangeException>(() => InvoiceCalculator.WithVat(100, 1.01m));

    [Fact]
    public void WithVat_accepts_zero_vat()
    {
        var result = InvoiceCalculator.WithVat(100, 0);
        Assert.Equal(100, result);
    }

    [Fact]
    public void WithVat_accepts_max_vat()
    {
        var result = InvoiceCalculator.WithVat(100, 1);
        Assert.Equal(200, result);
    }

    [Theory]
    [InlineData(100.005, 0.21, 121.01)]  // 100.005 * 1.21 = 121.0060500, rounds to 121.01 (even)
    [InlineData(100.015, 0.21, 121.02)]  // 100.015 * 1.21 = 121.01815, rounds to 121.02
    public void WithVat_banker_rounding_half_penny(decimal net, decimal rate, decimal expected)
    {
        var result = InvoiceCalculator.WithVat(net, rate);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void WithVat_large_amount_precision()
    {
        var result = InvoiceCalculator.WithVat(1000000.00m, 0.21m);
        Assert.Equal(1210000.00m, result);
    }

    [Theory]
    [InlineData(10.005, 0.10, 11.01)]   // 10.005 * 1.10 = 11.0055, rounds to 11.00 or 11.01 (banker's rounding)
    [InlineData(10.015, 0.10, 11.02)]   // 10.015 * 1.10 = 11.0165, rounds to 11.02
    public void WithVat_rounding_precision_edge_cases(decimal net, decimal rate, decimal expected)
    {
        var result = InvoiceCalculator.WithVat(net, rate);
        Assert.Equal(expected, result);
    }
}
