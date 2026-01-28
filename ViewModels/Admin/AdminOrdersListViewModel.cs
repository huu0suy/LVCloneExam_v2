using LVCloneExam.Models;

namespace LVCloneExam.ViewModels.Admin;

public class AdminOrdersListViewModel
{
    public string? Status { get; set; }
    public string? PaymentStatus { get; set; }
    public string? Email { get; set; }
    public string? OrderNumber { get; set; }

    public DateTime? From { get; set; }
    public DateTime? To { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public int Total { get; set; }

    public List<Order> Items { get; set; } = new();
}
