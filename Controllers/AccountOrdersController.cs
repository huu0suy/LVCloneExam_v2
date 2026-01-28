using LVCloneExam.Data;
using LVCloneExam.Models;
using LVCloneExam.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LVCloneExam.Controllers;

/// <summary>
/// Simple "My orders" pages for logged-in customers.
/// Route: /account/orders
/// </summary>
[Authorize]
[Route("account/orders")]
public class AccountOrdersController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public AccountOrdersController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Account", new { returnUrl = "/account/orders" });

        var orders = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.UserId == user.Id)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        return View(orders);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Account");

        var order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null) return NotFound();
        if (order.UserId != user.Id) return Forbid();

        var history = await _db.OrderStatusHistories
            .AsNoTracking()
            .Where(h => h.OrderId == order.Id)
            .OrderBy(h => h.CreatedAt)
            .ToListAsync();

        // Backward compatible: if timeline table was added after an order was created.
        if (!history.Any())
        {
            history = new List<OrderStatusHistory>
            {
                new() { OrderId = order.Id, Status = OrderStatuses.Pending, Note = "Đơn hàng được tạo", CreatedAt = order.CreatedAt },
                new() { OrderId = order.Id, Status = order.Status, Note = "Trạng thái hiện tại", CreatedAt = order.CreatedAt.AddMinutes(1) }
            }
            .Where(x => !string.IsNullOrWhiteSpace(x.Status))
            .GroupBy(x => x.Status)
            .Select(g => g.OrderBy(e => e.CreatedAt).First())
            .OrderBy(e => e.CreatedAt)
            .ToList();
        }

        var vm = new MyOrderDetailsViewModel
        {
            Order = order,
            History = history
        };

        return View(vm);
    }

    [HttpPost("{id:int}/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Account");

        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null) return NotFound();
        if (order.UserId != user.Id) return Forbid();

        if (order.Status == OrderStatuses.Cancelled)
        {
            TempData["Toast"] = "Đơn hàng đã được hủy trước đó.";
            TempData["ToastType"] = "info";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Only allow cancel when not shipped yet (demo rule)
        if (order.Status != OrderStatuses.Pending && order.Status != OrderStatuses.Processing)
        {
            TempData["Toast"] = "Không thể hủy đơn ở trạng thái hiện tại.";
            TempData["ToastType"] = "warn";
            return RedirectToAction(nameof(Details), new { id });
        }

        await using var tx = await _db.Database.BeginTransactionAsync();

        if (!order.StockRestocked)
        {
            var productIds = order.Items.Select(i => i.ProductId).Distinct().ToList();
            var products = await _db.Products.Where(p => productIds.Contains(p.Id)).ToListAsync();
            var map = products.ToDictionary(p => p.Id, p => p);
            foreach (var it in order.Items)
            {
                if (map.TryGetValue(it.ProductId, out var p))
                    p.Stock += it.Quantity;
            }
            order.StockRestocked = true;
        }

        order.Status = OrderStatuses.Cancelled;
        _db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            Status = OrderStatuses.Cancelled,
            Note = "Khách hàng hủy đơn: đã hoàn tồn kho"
        });

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        TempData["Toast"] = "Đã hủy đơn và hoàn tồn kho.";
        TempData["ToastType"] = "success";
        return RedirectToAction(nameof(Details), new { id });
    }
}
