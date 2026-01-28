using System.ComponentModel.DataAnnotations;

namespace LVCloneExam.Models;

public class Order
{
    public int Id { get; set; }

    [StringLength(30)]
    public string OrderNumber { get; set; } = "";

    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    // Customer info (for guest checkout too)
    [Required, StringLength(120)]
    public string CustomerName { get; set; } = "";

    [Required, EmailAddress, StringLength(120)]
    public string Email { get; set; } = "";

    [Required, StringLength(30)]
    public string Phone { get; set; } = "";

    [Required, StringLength(200)]
    public string Address { get; set; } = "";

    [StringLength(80)]
    public string? District { get; set; }

    [StringLength(80)]
    public string? City { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }

    // Amounts
    public decimal Subtotal { get; set; }

    // Coupon / discounts
    [StringLength(40)]
    public string? CouponCode { get; set; }

    public decimal DiscountAmount { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal Total { get; set; }

    // For safe restock when canceling
    public bool StockRestocked { get; set; } = false;

    [StringLength(50)]
    public string Status { get; set; } = OrderStatuses.Pending;

    [StringLength(50)]
    public string PaymentMethod { get; set; } = PaymentMethods.COD;

    [StringLength(50)]
    public string PaymentStatus { get; set; } = PaymentStatuses.Unpaid;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<OrderItem> Items { get; set; } = new();

    // Optional timeline for status changes
    public List<OrderStatusHistory> StatusHistory { get; set; } = new();
}

public static class OrderStatuses
{
    public const string Pending = "Pending";
    public const string Processing = "Processing";
    public const string Shipped = "Shipped";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";
}

public static class PaymentMethods
{
    public const string COD = "COD";
    public const string BankTransfer = "BankTransfer";
    public const string MoMo = "MoMo";
    public const string VNPay = "VNPay";
    public const string Card = "Card";
}

public static class PaymentStatuses
{
    public const string Unpaid = "Unpaid";
    public const string Paid = "Paid";
    public const string Pending = "Pending";
    public const string Failed = "Failed";
}
