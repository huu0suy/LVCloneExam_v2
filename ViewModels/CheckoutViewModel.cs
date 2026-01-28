using System.ComponentModel.DataAnnotations;
using LVCloneExam.Models;

namespace LVCloneExam.ViewModels;

public class CheckoutViewModel
{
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

    [StringLength(40)]
    public string? CouponCode { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }

    [Required]
    public string PaymentMethod { get; set; } = PaymentMethods.COD;
}
