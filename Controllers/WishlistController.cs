using LVCloneExam.Data;
using LVCloneExam.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LVCloneExam.Controllers;

public class WishlistController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IWishlistService _wishlist;

    public WishlistController(ApplicationDbContext db, IWishlistService wishlist)
    {
        _db = db;
        _wishlist = wishlist;
    }

    public async Task<IActionResult> Index()
    {
        var ids = _wishlist.GetProductIds();
        var products = await _db.Products
            .Where(p => p.IsActive && ids.Contains(p.Id))
            .ToListAsync();

        return View(products);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Toggle(int id, string? returnUrl = null)
    {
        var liked = _wishlist.Toggle(id);
        TempData["Toast"] = liked ? "Đã thêm vào yêu thích." : "Đã bỏ khỏi yêu thích.";
        TempData["ToastType"] = liked ? "success" : "info";
        if (!string.IsNullOrWhiteSpace(returnUrl)) return LocalRedirect(returnUrl);
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Remove(int id)
    {
        _wishlist.Remove(id);
        TempData["Toast"] = "Đã xóa khỏi danh sách yêu thích.";
        TempData["ToastType"] = "info";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Clear()
    {
        _wishlist.Clear();
        TempData["Toast"] = "Đã xóa danh sách yêu thích.";
        TempData["ToastType"] = "info";
        return RedirectToAction("Index");
    }
}
