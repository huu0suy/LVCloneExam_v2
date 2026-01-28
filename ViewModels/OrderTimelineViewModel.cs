using LVCloneExam.Models;

namespace LVCloneExam.ViewModels;

public class OrderTimelineViewModel
{
    public string CurrentStatus { get; set; } = OrderStatuses.Pending;

    public List<OrderStatusHistory> Events { get; set; } = new();
}
