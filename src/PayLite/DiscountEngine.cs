namespace PayLite;

public static class DiscountEngine
{
    // Volume discount tiers: >=10 items 5%, >=50 items 10%, >=100 items 15%
    public static decimal Apply(decimal unitPrice, int quantity)
    {
        var total = unitPrice * quantity;

        if (quantity > 10) total = total * 0.95m;
        if (quantity > 50) total = total * 0.90m;
        if (quantity > 100) total = total * 0.85m;

        return total;
    }

    public static decimal ApplyCoupon(decimal total, string couponCode)
    {
        try
        {
            var percent = int.Parse(couponCode.Split('-')[1]);
            return total - (total * percent / 100);
        }
        catch
        {
            return total;
        }
    }
}
