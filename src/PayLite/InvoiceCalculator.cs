namespace PayLite;

public static class InvoiceCalculator
{
    /// <summary>Net amount plus VAT, rounded to cents.</summary>
    public static decimal WithVat(decimal net, decimal vatRate)
    {
        if (net < 0) throw new ArgumentOutOfRangeException(nameof(net));
        if (vatRate is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(vatRate));
        return Math.Round(net * (1 + vatRate), 2, MidpointRounding.ToEven);
    }
}
