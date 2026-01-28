using System.ComponentModel.DataAnnotations;

namespace LVCloneExam.Models;

public class Coupon
{
    public int Id { get; set; }

    [Required, StringLength(40)]
    public string Code { get; set; } = "";

    // Percent or Fixed or FreeShip
    [Required, StringLength(20)]
    public string Type { get; set; } = CouponTypes.Percent;

    // Percent: 10 means 10%. Fixed: amount.
    public decimal Value { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime? StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }

    public decimal? MinSubtotal { get; set; }
    public decimal? MaxDiscount { get; set; }

    public int? UsageLimit { get; set; }
    public int UsedCount { get; set; }
}

public static class CouponTypes
{
    public const string Percent = "Percent";
    public const string Fixed = "Fixed";
    public const string FreeShip = "FreeShip";
}
