using LVCloneExam.Data;
using LVCloneExam.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LVCloneExam.Controllers;

public class CartController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ICartService _cart;

    public CartController(ApplicationDbContext db, ICartService cart)
    {
        _db = db;
        _cart = cart;
    }

    public async Task<IActionResult> Index()
    {
        var items = _cart.GetItems().ToList();

        if (items.Any())
        {
            var ids = items.Select(i => i.ProductId).Distinct().ToList();
            var stocks = await _db.Products
                .AsNoTracking()
                .Where(p => ids.Contains(p.Id))
                .Select(p => new { p.Id, p.Stock, p.IsActive })
                .ToListAsync();

            ViewBag.StockById = stocks.ToDictionary(x => x.Id, x => x.Stock);
        }

        return View(items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int id, int qty = 1, string? returnUrl = null)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
        if (product == null) return NotFound();

        if (product.Stock <= 0)
        {
            TempData["Toast"] = "Sản phẩm này đã hết hàng.";
            TempData["ToastType"] = "error";
            if (!string.IsNullOrWhiteSpace(returnUrl)) return LocalRedirect(returnUrl);
            return RedirectToAction("Product", "Catalog", new { slug = product.Slug });
        }

        var safeQty = Math.Max(1, qty);
        var existingQty = _cart.GetItems().FirstOrDefault(x => x.ProductId == id)?.Quantity ?? 0;
        var remaining = product.Stock - existingQty;

        if (remaining <= 0)
        {
            TempData["Toast"] = $"Số lượng trong giỏ đã đạt tối đa tồn kho ({product.Stock}).";
            TempData["ToastType"] = "warn";
            if (!string.IsNullOrWhiteSpace(returnUrl)) return LocalRedirect(returnUrl);
            return RedirectToAction(nameof(Index));
        }

        var addQty = Math.Min(safeQty, remaining);

        _cart.Add(product, addQty);

        TempData["Toast"] = addQty == safeQty
            ? "Đã thêm vào giỏ hàng."
            : $"Đã thêm {addQty} sản phẩm (tồn kho còn {product.Stock}).";
        TempData["ToastType"] = addQty == safeQty ? "success" : "warn";

        if (!string.IsNullOrWhiteSpace(returnUrl)) return LocalRedirect(returnUrl);
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, int qty)
    {
        var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (product == null || !product.IsActive)
        {
            _cart.Remove(id);
            TempData["Toast"] = "Sản phẩm không còn khả dụng và đã được xóa khỏi giỏ.";
            TempData["ToastType"] = "warn";
            return RedirectToAction(nameof(Index));
        }

        var requested = qty;

        if (product.Stock <= 0)
        {
            _cart.Remove(id);
            TempData["Toast"] = "Sản phẩm đã hết hàng và đã được xóa khỏi giỏ.";
            TempData["ToastType"] = "warn";
            return RedirectToAction(nameof(Index));
        }

        var clamped = Math.Min(Math.Max(1, requested), product.Stock);
        _cart.UpdateQuantity(id, clamped);

        TempData["Toast"] = clamped == requested
            ? "Đã cập nhật số lượng."
            : $"Số lượng đã được giới hạn theo tồn kho ({product.Stock}).";
        TempData["ToastType"] = clamped == requested ? "info" : "warn";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Remove(int id)
    {
        _cart.Remove(id);
        TempData["Toast"] = "Đã xóa sản phẩm khỏi giỏ.";
        TempData["ToastType"] = "info";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Clear()
    {
        _cart.Clear();
        TempData["Toast"] = "Đã xóa giỏ hàng.";
        TempData["ToastType"] = "info";
        return RedirectToAction("Index");
    }
}
