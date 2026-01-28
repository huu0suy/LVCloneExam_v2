using LVCloneExam.Models;

namespace LVCloneExam.ViewModels;

public class MyOrderDetailsViewModel
{
    public Order Order { get; set; } = new();
    public List<OrderStatusHistory> History { get; set; } = new();
}
