using System.ComponentModel.DataAnnotations;

namespace LVCloneExam.Models;

/// <summary>
/// Timeline item for order status changes.
/// Kept lightweight for exam/demo purposes.
/// </summary>
public class OrderStatusHistory
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order? Order { get; set; }

    [Required, StringLength(50)]
    public string Status { get; set; } = OrderStatuses.Pending;

    [StringLength(200)]
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
