using PayLite;
using Xunit;

public class DiscountEngineTests
{
    #region Apply Tests

    [Theory]
    [InlineData(10, 5)]
    [InlineData(10, 9)]
    [InlineData(5, 1)]
    public void Apply_no_discount_below_10_items(decimal unitPrice, int quantity)
    {
        var expected = unitPrice * quantity;
        var result = DiscountEngine.Apply(unitPrice, quantity);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void Apply_boundary_exactly_10_items()
    {
        // quantity > 10 means exactly 10 should NOT get discount
        var result = DiscountEngine.Apply(10, 10);
        Assert.Equal(100, result);
    }

    [Fact]
    public void Apply_5_percent_discount_above_10()
    {
        // quantity = 11, only first condition (> 10) applies
        var result = DiscountEngine.Apply(10, 11);
        // total = 110, then * 0.95 = 104.5
        Assert.Equal(104.5m, result);
    }

    [Fact]
    public void Apply_boundary_exactly_50_items()
    {
        // quantity > 50 means exactly 50 should only get the 5% discount
        var result = DiscountEngine.Apply(10, 50);
        // total = 500, then * 0.95 = 475
        Assert.Equal(475m, result);
    }

    [Fact]
    public void Apply_10_percent_discount_above_50()
    {
        // quantity = 51, both conditions (> 10 and > 50) apply
        // This reveals the cumulative bug: 510 * 0.95 * 0.90 = 436.05
        var result = DiscountEngine.Apply(10, 51);
        Assert.Equal(436.05m, result);
    }

    [Fact]
    public void Apply_boundary_exactly_100_items()
    {
        // quantity > 100 means exactly 100 should get 5% and 10% (cumulative bug)
        var result = DiscountEngine.Apply(10, 100);
        // 1000 * 0.95 * 0.90 = 855
        Assert.Equal(855m, result);
    }

    [Fact]
    public void Apply_15_percent_discount_above_100()
    {
        // quantity = 101, all three conditions apply
        // This reveals the full cumulative bug: 1010 * 0.95 * 0.90 * 0.85
        var result = DiscountEngine.Apply(10, 101);
        // 1010 * 0.95 = 959.5
        // 959.5 * 0.90 = 863.55
        // 863.55 * 0.85 = 734.0175
        Assert.Equal(734.0175m, result);
    }

    [Fact]
    public void Apply_rejects_negative_quantity()
    {
        // The code doesn't validate, so it will calculate negative * unitPrice
        var result = DiscountEngine.Apply(10, -5);
        Assert.Equal(-50m, result);
    }

    [Fact]
    public void Apply_rejects_negative_price()
    {
        // The code doesn't validate, so it will calculate quantity * negative
        var result = DiscountEngine.Apply(-10, 5);
        Assert.Equal(-50m, result);
    }

    [Fact]
    public void Apply_zero_quantity()
    {
        var result = DiscountEngine.Apply(10, 0);
        Assert.Equal(0, result);
    }

    [Fact]
    public void Apply_zero_price()
    {
        var result = DiscountEngine.Apply(0, 50);
        Assert.Equal(0, result);
    }

    [Fact]
    public void Apply_decimal_precision()
    {
        // Test with a price that creates fractional cents
        var result = DiscountEngine.Apply(9.99m, 11);
        // 9.99 * 11 = 109.89
        // 109.89 * 0.95 = 104.3955
        // Note: Apply doesn't round, returns full precision
        Assert.Equal(104.3955m, result);
    }

    #endregion

    #region ApplyCoupon Tests

    [Fact]
    public void ApplyCoupon_null_coupon_code()
    {
        // Null will cause NullReferenceException, caught by try-catch, returns total unchanged
        var result = DiscountEngine.ApplyCoupon(100, null!);
        Assert.Equal(100, result);
    }

    [Fact]
    public void ApplyCoupon_invalid_format_no_dash()
    {
        // "FLAT10" has no dash, Split will succeed but [1] will fail or might work depending on implementation
        // Actually Split on a string without dash returns array of 1 element, so [1] throws IndexOutOfRangeException
        var result = DiscountEngine.ApplyCoupon(100, "FLAT10");
        Assert.Equal(100, result);
    }

    [Fact]
    public void ApplyCoupon_invalid_format_non_numeric()
    {
        // "CODE-ABC" will fail int.Parse, caught by try-catch, returns total unchanged
        var result = DiscountEngine.ApplyCoupon(100, "CODE-ABC");
        Assert.Equal(100, result);
    }

    [Fact]
    public void ApplyCoupon_valid_coupon_applies_discount()
    {
        // "SAVE-10" should apply 10% discount
        var result = DiscountEngine.ApplyCoupon(100, "SAVE-10");
        // 100 - (100 * 10 / 100) = 100 - 10 = 90
        Assert.Equal(90, result);
    }

    [Fact]
    public void ApplyCoupon_zero_percent_coupon()
    {
        var result = DiscountEngine.ApplyCoupon(100, "CODE-0");
        // 100 - (100 * 0 / 100) = 100
        Assert.Equal(100, result);
    }

    [Fact]
    public void ApplyCoupon_hundred_percent_coupon()
    {
        var result = DiscountEngine.ApplyCoupon(100, "FREE-100");
        // 100 - (100 * 100 / 100) = 100 - 100 = 0
        Assert.Equal(0, result);
    }

    [Fact]
    public void ApplyCoupon_negative_percent_coupon()
    {
        // Testing "CODE--10" - Split on '-' gives ["CODE", "", "10"]
        // [1] is empty string "", int.Parse("") throws FormatException
        // Caught by try-catch, returns total unchanged
        var result = DiscountEngine.ApplyCoupon(100, "CODE--10");
        Assert.Equal(100, result);
    }

    [Fact]
    public void ApplyCoupon_over_100_percent_coupon()
    {
        // "CODE-150" should theoretically give negative result
        var result = DiscountEngine.ApplyCoupon(100, "SUPER-150");
        // 100 - (100 * 150 / 100) = 100 - 150 = -50
        Assert.Equal(-50, result);
    }

    [Fact]
    public void ApplyCoupon_rounding_result()
    {
        // Test with a value that creates fractional cents
        var result = DiscountEngine.ApplyCoupon(99.99m, "SAVE-15");
        // 99.99 - (99.99 * 15 / 100) = 99.99 - 14.9985 = 84.9915
        // Note: ApplyCoupon doesn't round, returns full precision
        Assert.Equal(84.9915m, result);
    }

    [Fact]
    public void ApplyCoupon_empty_string_coupon()
    {
        // Empty string Split('-') returns [""], [1] throws IndexOutOfRangeException
        var result = DiscountEngine.ApplyCoupon(100, "");
        Assert.Equal(100, result);
    }

    [Fact]
    public void ApplyCoupon_whitespace_coupon()
    {
        // Just whitespace, no dash
        var result = DiscountEngine.ApplyCoupon(100, "   ");
        Assert.Equal(100, result);
    }

    [Fact]
    public void ApplyCoupon_multiple_dashes()
    {
        // "SAVE-10-EXTRA" splits to ["SAVE", "10", "EXTRA"], [1] = "10", should work
        var result = DiscountEngine.ApplyCoupon(100, "SAVE-10-EXTRA");
        Assert.Equal(90, result);
    }

    [Fact]
    public void ApplyCoupon_dash_at_start()
    {
        // "-10" splits to ["", "10"], [1] = "10", should work
        var result = DiscountEngine.ApplyCoupon(100, "-10");
        Assert.Equal(90, result);
    }

    [Fact]
    public void ApplyCoupon_large_discount_value()
    {
        // Test with very large percentage
        var result = DiscountEngine.ApplyCoupon(100, "HUGE-1000");
        // 100 - (100 * 1000 / 100) = 100 - 1000 = -900
        Assert.Equal(-900, result);
    }

    #endregion
}
