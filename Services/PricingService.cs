using LVCloneExam.Data;
using LVCloneExam.Models;
using Microsoft.EntityFrameworkCore;

namespace LVCloneExam.Services;

public record CheckoutQuote(decimal Subtotal, decimal Discount, decimal Shipping, decimal Total,
    string? AppliedCouponCode, string? CouponMessage);

public static class PricingService
{
    // Simple shipping rules for demo (eat points when explaining in README)
    public static decimal CalculateShipping(decimal subtotal, string? city, string? district)
    {
        if (subtotal <= 0) return 0m;

        var c = (city ?? "").Trim().ToLowerInvariant();
        var baseFee = 30000m;

        if (c.Contains("ho chi minh") || c.Contains("hồ chí minh") || c.Contains("hcm") || c.Contains("sài gòn") || c.Contains("sai gon"))
            baseFee = 20000m;
        else if (c.Contains("ha noi") || c.Contains("hà nội"))
            baseFee = 20000m;
        else if (!string.IsNullOrWhiteSpace(c))
            baseFee = 40000m;

        // Free ship by threshold
        if (subtotal >= 2_000_000m) return 0m;

        return baseFee;
    }

    public static async Task<CheckoutQuote> QuoteAsync(ApplicationDbContext db, decimal subtotal, string? couponCode,
        string? city, string? district)
    {
        var shipping = CalculateShipping(subtotal, city, district);
        var discount = 0m;
        string? applied = null;
        string? message = null;

        var code = (couponCode ?? "").Trim();
        if (!string.IsNullOrWhiteSpace(code))
        {
            var coupon = await db.Coupons.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Code.ToLower() == code.ToLower());

            if (coupon == null)
            {
                message = "Mã giảm giá không tồn tại.";
            }
            else
            {
                var now = DateTime.UtcNow;
                if (!coupon.IsActive) message = "Mã giảm giá đang bị tạm khóa.";
                else if (coupon.StartsAt.HasValue && coupon.StartsAt.Value > now) message = "Mã giảm giá chưa đến thời gian áp dụng.";
                else if (coupon.EndsAt.HasValue && coupon.EndsAt.Value < now) message = "Mã giảm giá đã hết hạn.";
                else if (coupon.UsageLimit.HasValue && coupon.UsedCount >= coupon.UsageLimit.Value) message = "Mã giảm giá đã hết lượt sử dụng.";
                else if (coupon.MinSubtotal.HasValue && subtotal < coupon.MinSubtotal.Value) message = $"Đơn tối thiểu {coupon.MinSubtotal.Value:n0} đ để áp dụng.";
                else
                {
                    applied = coupon.Code;

                    if (coupon.Type == CouponTypes.FreeShip)
                    {
                        shipping = 0m;
                        message = "Đã áp dụng miễn phí vận chuyển.";
                    }
                    else if (coupon.Type == CouponTypes.Fixed)
                    {
                        discount = coupon.Value;
                        message = "Đã áp dụng mã giảm giá.";
                    }
                    else // Percent
                    {
                        discount = Math.Round(subtotal * (coupon.Value / 100m), 0);
                        message = $"Đã áp dụng {coupon.Value:n0}% giảm giá.";
                    }

                    if (coupon.MaxDiscount.HasValue && discount > coupon.MaxDiscount.Value)
                        discount = coupon.MaxDiscount.Value;

                    if (discount > subtotal) discount = subtotal;
                }
            }
        }

        var total = subtotal - discount + shipping;
        if (total < 0) total = 0m;

        return new CheckoutQuote(subtotal, discount, shipping, total, applied, message);
    }
}
