using System.ComponentModel.DataAnnotations;

namespace LVCloneExam.Models;

public class PaymentTransaction
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order? Order { get; set; }

    [StringLength(50)]
    public string Method { get; set; } = "";

    [StringLength(60)]
    public string Status { get; set; } = "";

    public decimal Amount { get; set; }

    [StringLength(120)]
    public string Reference { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
