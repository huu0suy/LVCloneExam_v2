namespace LVCloneExam.ViewModels.Admin;

public class AdminDashboardViewModel
{
    public int ProductCount { get; set; }
    public int OrderCount { get; set; }
    public int PendingOrders { get; set; }
    public double RevenuePaid { get; set; }
    public double RevenueToday { get; set; }
    public int OrdersToday { get; set; }
    public int UserCount { get; set; }
    public int FailedRegs { get; set; }

    public List<(string Status, int Count)> StatusBuckets { get; set; } = new();
    public List<TopProductRow> TopProducts { get; set; } = new();
    public List<RecentOrderRow> RecentOrders { get; set; } = new();
}

public class TopProductRow
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public double Revenue { get; set; }
}

public class RecentOrderRow
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string Status { get; set; } = "";
    public string PaymentStatus { get; set; } = "";
    public double Total { get; set; }
    public DateTime CreatedAt { get; set; }
}