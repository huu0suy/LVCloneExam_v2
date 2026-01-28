using LVCloneExam.Data;
using LVCloneExam.Models;
using LVCloneExam.Services;
using LVCloneExam.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LVCloneExam.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class OrdersController : Controller
{
    private readonly ApplicationDbContext _db;

    public OrdersController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? status, string? paymentStatus, string? email, string? orderNumber,
        DateTime? from, DateTime? to, int page = 1, int pageSize = 20)
    {
        var q = _db.Orders.AsQueryable();

        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(o => o.Status == status);
        if (!string.IsNullOrWhiteSpace(paymentStatus)) q = q.Where(o => o.PaymentStatus == paymentStatus);
        if (!string.IsNullOrWhiteSpace(email)) q = q.Where(o => o.Email.Contains(email));
        if (!string.IsNullOrWhiteSpace(orderNumber)) q = q.Where(o => o.OrderNumber.Contains(orderNumber));

        if (from.HasValue) q = q.Where(o => o.CreatedAt >= from.Value);
        if (to.HasValue) q = q.Where(o => o.CreatedAt <= to.Value);

        var total = await q.CountAsync();

        page = page < 1 ? 1 : page;
        pageSize = pageSize < 5 ? 5 : pageSize;

        var items = await q
            .Include(o => o.Items)
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var vm = new AdminOrdersListViewModel
        {
            Status = status,
            PaymentStatus = paymentStatus,
            Email = email,
            OrderNumber = orderNumber,
            From = from,
            To = to,
            Page = page,
            PageSize = pageSize,
            Total = total,
            Items = items
        };

        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null) return NotFound();

        var txs = await _db.PaymentTransactions
            .Where(t => t.OrderId == order.Id)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        var history = await _db.OrderStatusHistories
            .AsNoTracking()
            .Where(h => h.OrderId == order.Id)
            .OrderBy(h => h.CreatedAt)
            .ToListAsync();

        ViewBag.Transactions = txs;
        ViewBag.History = history;
        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string status)
    {
        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return NotFound();

        var old = order.Status;
        if (!string.Equals(old, status, StringComparison.OrdinalIgnoreCase))
        {
            // If cancelling: restock (only once)
            if (string.Equals(status, OrderStatuses.Cancelled, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(old, OrderStatuses.Cancelled, StringComparison.OrdinalIgnoreCase)
                && !order.StockRestocked)
            {
                await using var tx = await _db.Database.BeginTransactionAsync();
                var productIds = order.Items.Select(i => i.ProductId).Distinct().ToList();
                var products = await _db.Products.Where(p => productIds.Contains(p.Id)).ToListAsync();
                var map = products.ToDictionary(p => p.Id, p => p);
                foreach (var it in order.Items)
                {
                    if (map.TryGetValue(it.ProductId, out var p))
                        p.Stock += it.Quantity;
                }
                order.StockRestocked = true;
                order.Status = status;
                _db.OrderStatusHistories.Add(new OrderStatusHistory
                {
                    OrderId = order.Id,
                    Status = status,
                    Note = "Admin hủy đơn: đã hoàn tồn kho"
                });
                await _db.SaveChangesAsync();
                await tx.CommitAsync();

                TempData["Toast"] = "Đã hủy đơn và hoàn tồn kho.";
                TempData["ToastType"] = "success";
                return RedirectToAction(nameof(Details), new { id });
            }

            order.Status = status;
            _db.OrderStatusHistories.Add(new OrderStatusHistory
            {
                OrderId = order.Id,
                Status = status,
                Note = $"Cập nhật bởi Admin: {old} → {status}"
            });
        }

        await _db.SaveChangesAsync();

        TempData["Toast"] = "Đã cập nhật trạng thái đơn.";
        TempData["ToastType"] = "success";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePayment(int id, string paymentStatus)
    {
        var order = await _db.Orders.FindAsync(id);
        if (order == null) return NotFound();

        var old = order.PaymentStatus;
        order.PaymentStatus = paymentStatus;
        if (!string.Equals(old, paymentStatus, StringComparison.OrdinalIgnoreCase))
        {
            _db.OrderStatusHistories.Add(new OrderStatusHistory
            {
                OrderId = order.Id,
                Status = order.Status,
                Note = $"Cập nhật thanh toán: {old} → {paymentStatus}"
            });
        }

        await _db.SaveChangesAsync();

        TempData["Toast"] = "Đã cập nhật trạng thái thanh toán.";
        TempData["ToastType"] = "success";
        return RedirectToAction(nameof(Details), new { id });
    }
}
