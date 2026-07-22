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
}
