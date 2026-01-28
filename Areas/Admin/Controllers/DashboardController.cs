using LVCloneExam.Data;
using LVCloneExam.Services;
using LVCloneExam.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LVCloneExam.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _db;

    public DashboardController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var utcToday = DateTime.UtcNow.Date;
        var vm = new AdminDashboardViewModel
        {
            ProductCount = await _db.Products.CountAsync(),
            OrderCount = await _db.Orders.CountAsync(),
            PendingOrders = await _db.Orders.CountAsync(o => o.Status == "Pending"),
            RevenuePaid = await _db.Orders.Where(o => o.PaymentStatus == "Paid").SumAsync(o => (double)o.Total),
            RevenueToday = await _db.Orders.Where(o => o.PaymentStatus == "Paid" && o.CreatedAt >= utcToday).SumAsync(o => (double)o.Total),
            OrdersToday = await _db.Orders.CountAsync(o => o.CreatedAt >= utcToday),
            UserCount = await _db.Users.CountAsync(),
            FailedRegs = await _db.RegistrationAttempts.CountAsync(a => !a.IsSuccess)
        };

        // Status distribution
        // NOTE: EF Core with SQLite struggles to translate ValueTuple projections
        // (e.g. Select(g => (g.Key, g.Count())) + OrderBy(Item2)).
        // Use an anonymous type for SQL translation, then map to tuples in-memory.
        var statusBuckets = await _db.Orders
            .AsNoTracking()
            .GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToListAsync();

        vm.StatusBuckets = statusBuckets
            .Select(x => (x.Status, x.Count))
            .ToList();

        // Top products by paid orders (simple)
        vm.TopProducts = await (from it in _db.OrderItems
                join o in _db.Orders on it.OrderId equals o.Id
                where o.PaymentStatus == "Paid" && o.Status != "Cancelled"
                group new { it, o } by new { it.ProductId, it.ProductName } into g
                orderby g.Sum(x => x.it.Quantity) descending
                select new TopProductRow
                {
                    ProductId = g.Key.ProductId,
                    ProductName = g.Key.ProductName,
                    Quantity = g.Sum(x => x.it.Quantity),
                    Revenue = g.Sum(x => (double)(x.it.UnitPrice * x.it.Quantity))
                })
            .Take(5)
            .ToListAsync();

        vm.RecentOrders = await _db.Orders
            .AsNoTracking()
            .OrderByDescending(o => o.CreatedAt)
            .Take(6)
            .Select(o => new RecentOrderRow
            {
                Id = o.Id,
                OrderNumber = o.OrderNumber,
                CustomerName = o.CustomerName,
                Status = o.Status,
                PaymentStatus = o.PaymentStatus,
                Total = (double)o.Total,
                CreatedAt = o.CreatedAt
            })
            .ToListAsync();

        return View(vm);
    }
}
