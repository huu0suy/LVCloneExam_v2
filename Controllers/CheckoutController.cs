using LVCloneExam.Data;
using LVCloneExam.Models;
using LVCloneExam.Services;
using LVCloneExam.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LVCloneExam.Controllers;

public class CheckoutController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ICartService _cart;
    private readonly UserManager<ApplicationUser> _userManager;

    public CheckoutController(ApplicationDbContext db, ICartService cart, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _cart = cart;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var cartItems = _cart.GetItems().ToList();

        if (!cartItems.Any())
        {
            TempData["Toast"] = "Giỏ hàng đang trống.";
            TempData["ToastType"] = "info";
            return RedirectToAction("Index", "Cart");
        }

        // Re-validate stock before showing checkout (avoid ordering over stock)
        var ids = cartItems.Select(i => i.ProductId).Distinct().ToList();
        var products = await _db.Products
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .Select(p => new { p.Id, p.Name, p.Stock, p.IsActive })
            .ToListAsync();

        var map = products.ToDictionary(p => p.Id, p => p);
        var messages = new List<string>();
        var changed = false;

        foreach (var it in cartItems)
        {
            if (!map.TryGetValue(it.ProductId, out var p) || !p.IsActive)
            {
                _cart.Remove(it.ProductId);
                changed = true;
                messages.Add($"Đã xóa sản phẩm không còn khả dụng: {it.Name}.");
                continue;
            }

            if (p.Stock <= 0)
            {
                _cart.Remove(it.ProductId);
                changed = true;
                messages.Add($"{p.Name} đã hết hàng và đã được xóa khỏi giỏ.");
                continue;
            }

            if (it.Quantity > p.Stock)
            {
                _cart.UpdateQuantity(it.ProductId, p.Stock);
                changed = true;
                messages.Add($"{p.Name} chỉ còn {p.Stock} sản phẩm. Giỏ hàng đã được cập nhật.");
            }
        }

        if (changed)
        {
            TempData["Toast"] = messages.Count > 0 ? string.Join(" ", messages.Take(2)) : "Giỏ hàng đã được cập nhật theo tồn kho.";
            TempData["ToastType"] = "warn";
            return RedirectToAction("Index", "Cart");
        }

        var vm = new CheckoutViewModel();

        // Pre-fill if logged in
        if (User.Identity?.IsAuthenticated == true)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user != null)
            {
                vm.CustomerName = user.FullName ?? "";
                vm.Email = user.Email ?? "";
                vm.Phone = user.PhoneNumber ?? "";
            }
        }

        var subtotal = _cart.GetSubtotal();
        var quote = await PricingService.QuoteAsync(_db, subtotal, null, null, null);
        ViewBag.Subtotal = quote.Subtotal;
        ViewBag.Discount = quote.Discount;
        ViewBag.Shipping = quote.Shipping;
        ViewBag.Total = quote.Total;
        ViewBag.CouponMessage = quote.CouponMessage;
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Quote(string? couponCode, string? city, string? district)
    {
        var subtotal = _cart.GetSubtotal();
        var quote = await PricingService.QuoteAsync(_db, subtotal, couponCode, city, district);
        return Json(new
        {
            subtotal = quote.Subtotal,
            discount = quote.Discount,
            shipping = quote.Shipping,
            total = quote.Total,
            appliedCouponCode = quote.AppliedCouponCode,
            message = quote.CouponMessage
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutViewModel vm)
    {
        var items = _cart.GetItems().ToList();
        if (!items.Any())
        {
            TempData["Toast"] = "Giỏ hàng đang trống.";
            TempData["ToastType"] = "info";
            return RedirectToAction("Index", "Cart");
        }

        if (!ModelState.IsValid)
        {
            // Use distinct variable names here to avoid CS0136 (shadowing)
            // because we compute another subtotal/quote later when ModelState is valid.
            var subtotalInvalid = _cart.GetSubtotal();
            var quoteInvalid = await PricingService.QuoteAsync(_db, subtotalInvalid, vm.CouponCode, vm.City, vm.District);
            ViewBag.Subtotal = quoteInvalid.Subtotal;
            ViewBag.Discount = quoteInvalid.Discount;
            ViewBag.Shipping = quoteInvalid.Shipping;
            ViewBag.Total = quoteInvalid.Total;
            ViewBag.CouponMessage = quoteInvalid.CouponMessage;
            return View("Index", vm);
        }

        // Validate stock + create order in ONE db transaction
        await using var dbTx = await _db.Database.BeginTransactionAsync();

        var productIds = items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToListAsync();

        var productMap = products.ToDictionary(p => p.Id, p => p);

        var issues = new List<string>();
        foreach (var it in items)
        {
            if (!productMap.TryGetValue(it.ProductId, out var p) || !p.IsActive)
            {
                issues.Add($"Sản phẩm không còn khả dụng: {it.Name}.");
                continue;
            }
            if (p.Stock <= 0)
            {
                issues.Add($"{p.Name} đã hết hàng.");
                continue;
            }
            if (p.Stock < it.Quantity)
            {
                issues.Add($"{p.Name} chỉ còn {p.Stock} sản phẩm.");
            }
        }

        if (issues.Any())
        {
            // Sync cart with current stock (remove/clamp) and ask user to review cart
            foreach (var it in items)
            {
                if (!productMap.TryGetValue(it.ProductId, out var p) || !p.IsActive || p.Stock <= 0)
                {
                    _cart.Remove(it.ProductId);
                }
                else if (it.Quantity > p.Stock)
                {
                    _cart.UpdateQuantity(it.ProductId, p.Stock);
                }
            }

            await dbTx.RollbackAsync();
            TempData["Toast"] = issues.Count == 1 ? issues[0] : "Một số sản phẩm đã thay đổi tồn kho. Vui lòng kiểm tra lại giỏ hàng.";
            TempData["ToastType"] = "error";
            return RedirectToAction("Index", "Cart");
        }

        var subtotal = _cart.GetSubtotal();
        var quote = await PricingService.QuoteAsync(_db, subtotal, vm.CouponCode, vm.City, vm.District);

        // If user entered a code but it is invalid, force them to fix it.
        if (!string.IsNullOrWhiteSpace(vm.CouponCode) && quote.AppliedCouponCode == null)
        {
            await dbTx.RollbackAsync();
            ModelState.AddModelError(nameof(vm.CouponCode), quote.CouponMessage ?? "Mã giảm giá không hợp lệ.");

            ViewBag.Subtotal = quote.Subtotal;
            ViewBag.Discount = quote.Discount;
            ViewBag.Shipping = quote.Shipping;
            ViewBag.Total = quote.Total;
            ViewBag.CouponMessage = quote.CouponMessage;
            return View("Index", vm);
        }

        // Deduct stock (after pricing/coupon validation)
        foreach (var it in items)
        {
            var p = productMap[it.ProductId];
            p.Stock -= it.Quantity;
        }

        // Reserve coupon usage (simple demo counter)
        Coupon? usedCoupon = null;
        if (quote.AppliedCouponCode != null)
        {
            usedCoupon = await _db.Coupons.FirstOrDefaultAsync(c => c.Code.ToLower() == quote.AppliedCouponCode.ToLower());
            if (usedCoupon?.UsageLimit != null)
            {
                usedCoupon.UsedCount += 1;
            }
        }

        var shipping = quote.Shipping;
        var discount = quote.Discount;
        var total = quote.Total;

        var paidNow = vm.PaymentMethod != PaymentMethods.COD;
        var initialStatus = paidNow ? OrderStatuses.Processing : OrderStatuses.Pending;

        var order = new Order
        {
            OrderNumber = $"LV{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}",
            CustomerName = vm.CustomerName,
            Email = vm.Email,
            Phone = vm.Phone,
            Address = vm.Address,
            District = vm.District,
            City = vm.City,
            Note = vm.Note,
            Subtotal = subtotal,
            CouponCode = quote.AppliedCouponCode,
            DiscountAmount = discount,
            ShippingFee = shipping,
            Total = total,
            PaymentMethod = vm.PaymentMethod,
            Status = initialStatus,
            PaymentStatus = paidNow ? PaymentStatuses.Paid : PaymentStatuses.Unpaid
        };

        if (User.Identity?.IsAuthenticated == true)
        {
            var user = await _userManager.GetUserAsync(User);
            order.UserId = user?.Id;
        }

        // Snapshot items
        foreach (var it in items)
        {
            var p = productMap[it.ProductId];
            order.Items.Add(new OrderItem
            {
                ProductId = p.Id,
                ProductName = p.Name,
                UnitPrice = it.UnitPrice,
                Quantity = it.Quantity,
                ImageFile = it.ImageFile
            });
        }

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        // Timeline
        _db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            Status = OrderStatuses.Pending,
            Note = quote.AppliedCouponCode == null
                ? "Đơn hàng được tạo"
                : $"Đơn hàng được tạo (Coupon: {quote.AppliedCouponCode})"
        });
        if (initialStatus == OrderStatuses.Processing)
        {
            _db.OrderStatusHistories.Add(new OrderStatusHistory
            {
                OrderId = order.Id,
                Status = OrderStatuses.Processing,
                Note = "Thanh toán online: đã xác nhận (mô phỏng)"
            });
        }

        // Create payment transaction (simulated)
        var payTx = new PaymentTransaction
        {
            OrderId = order.Id,
            Method = vm.PaymentMethod,
            Amount = total,
            Status = vm.PaymentMethod == PaymentMethods.COD ? PaymentStatuses.Pending : PaymentStatuses.Paid,
            Reference = $"SIM-{Guid.NewGuid().ToString("N")[..10].ToUpper()}"
        };
        _db.PaymentTransactions.Add(payTx);

        await _db.SaveChangesAsync();

        await dbTx.CommitAsync();

        _cart.Clear();
        return RedirectToAction(nameof(Success), new { id = order.Id });
    }

    public async Task<IActionResult> Success(int id)
    {
        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null) return NotFound();

        var tx = await _db.PaymentTransactions
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefaultAsync(t => t.OrderId == order.Id);

        var history = await _db.OrderStatusHistories
            .AsNoTracking()
            .Where(h => h.OrderId == order.Id)
            .OrderBy(h => h.CreatedAt)
            .ToListAsync();

        ViewBag.Transaction = tx;
        ViewBag.History = history;
        return View(order);
    }
}
