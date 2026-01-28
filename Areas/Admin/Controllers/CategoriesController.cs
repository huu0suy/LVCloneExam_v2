using LVCloneExam.Data;
using LVCloneExam.Models;
using LVCloneExam.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LVCloneExam.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class CategoriesController : Controller
{
    private readonly ApplicationDbContext _db;

    public CategoriesController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var items = await _db.Categories.OrderBy(c => c.Group).ThenBy(c => c.SortOrder).ToListAsync();
        return View(items);
    }

    public IActionResult Create() => View(new Category());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Category model)
    {
        if (!ModelState.IsValid) return View(model);

        model.Slug = string.IsNullOrWhiteSpace(model.Slug) ? SlugHelper.Slugify(model.Name) : SlugHelper.Slugify(model.Slug);
        _db.Categories.Add(model);
        await _db.SaveChangesAsync();

        TempData["Toast"] = "Đã tạo danh mục.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var item = await _db.Categories.FindAsync(id);
        if (item == null) return NotFound();
        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Category model)
    {
        if (!ModelState.IsValid) return View(model);

        var item = await _db.Categories.FindAsync(id);
        if (item == null) return NotFound();

        item.Name = model.Name;
        item.Slug = string.IsNullOrWhiteSpace(model.Slug) ? SlugHelper.Slugify(model.Name) : SlugHelper.Slugify(model.Slug);
        item.Group = model.Group;
        item.ImageFile = model.ImageFile;
        item.SortOrder = model.SortOrder;
        item.IsActive = model.IsActive;

        await _db.SaveChangesAsync();
        TempData["Toast"] = "Đã cập nhật danh mục.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _db.Categories.FindAsync(id);
        if (item == null) return NotFound();

        // soft delete to avoid FK issues
        item.IsActive = false;
        await _db.SaveChangesAsync();

        TempData["Toast"] = "Đã ẩn danh mục.";
        return RedirectToAction(nameof(Index));
    }
}
