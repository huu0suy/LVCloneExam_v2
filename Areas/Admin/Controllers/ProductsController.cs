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
public class ProductsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IWebHostEnvironment _env;

    private async Task<string> MakeUniqueSlugAsync(string baseSlug, int? excludeId = null)
    {
        var slug = baseSlug;
        var i = 2;

        while (await _db.Products.AnyAsync(p => p.Slug == slug && (!excludeId.HasValue || p.Id != excludeId.Value)))
        {
            slug = $"{baseSlug}-{i}";
            i++;
        }

        return slug;
    }

    public ProductsController(ApplicationDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    public async Task<IActionResult> Index()
    {
        var items = await _db.Products
            .Include(p => p.Category)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        return View(items);
    }

    public async Task<IActionResult> Create()
    {
        ViewBag.Categories = await _db.Categories.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
        return View(new AdminProductEditViewModel { IsActive = true, Stock = 10 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminProductEditViewModel vm)
    {
        ViewBag.Categories = await _db.Categories.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
        if (!ModelState.IsValid) return View(vm);

        var baseSlug = SlugHelper.Slugify(vm.Name);
        var slug = await MakeUniqueSlugAsync(baseSlug);

        var product = new Product
        {
            Name = vm.Name,
            Slug = slug,
            CategoryId = vm.CategoryId,
            Price = vm.Price,
            ShortDescription = vm.ShortDescription,
            DescriptionHtml = vm.DescriptionHtml,
            PrimaryImage = vm.PrimaryImage ?? "",
            IsFeatured = vm.IsFeatured,
            CollectionTag = vm.CollectionTag,
            Stock = vm.Stock,
            IsActive = vm.IsActive
        };

        // Upload (optional)
        if (vm.UploadImage != null && vm.UploadImage.Length > 0)
        {
            var uploadsDir = Path.Combine(_env.WebRootPath, "uploads");
            Directory.CreateDirectory(uploadsDir);

            var fileName = Path.GetFileName(vm.UploadImage.FileName);
            var savePath = Path.Combine(uploadsDir, fileName);

            using var fs = new FileStream(savePath, FileMode.Create);
            await vm.UploadImage.CopyToAsync(fs);

            product.PrimaryImage = "uploads/" + fileName; // handled by Url.Content
        }

        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        TempData["Toast"] = "Đã tạo sản phẩm.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product == null) return NotFound();

        ViewBag.Categories = await _db.Categories.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();

        var vm = new AdminProductEditViewModel
        {
            Id = product.Id,
            Name = product.Name,
            CategoryId = product.CategoryId,
            Price = product.Price,
            ShortDescription = product.ShortDescription,
            DescriptionHtml = product.DescriptionHtml,
            PrimaryImage = product.PrimaryImage,
            IsFeatured = product.IsFeatured,
            CollectionTag = product.CollectionTag,
            Stock = product.Stock,
            IsActive = product.IsActive
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AdminProductEditViewModel vm)
    {
        ViewBag.Categories = await _db.Categories.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
        if (!ModelState.IsValid) return View(vm);

        var product = await _db.Products.FindAsync(id);
        if (product == null) return NotFound();

        var baseSlug = SlugHelper.Slugify(vm.Name);
        var slug = await MakeUniqueSlugAsync(baseSlug, product.Id);

        product.Name = vm.Name;
        product.Slug = slug;
        product.CategoryId = vm.CategoryId;
        product.Price = vm.Price;
        product.ShortDescription = vm.ShortDescription;
        product.DescriptionHtml = vm.DescriptionHtml;
        product.IsFeatured = vm.IsFeatured;
        product.CollectionTag = vm.CollectionTag;
        product.Stock = vm.Stock;
        product.IsActive = vm.IsActive;

        if (!string.IsNullOrWhiteSpace(vm.PrimaryImage))
            product.PrimaryImage = vm.PrimaryImage;

        if (vm.UploadImage != null && vm.UploadImage.Length > 0)
        {
            var uploadsDir = Path.Combine(_env.WebRootPath, "uploads");
            Directory.CreateDirectory(uploadsDir);

            var fileName = Path.GetFileName(vm.UploadImage.FileName);
            var savePath = Path.Combine(uploadsDir, fileName);

            using var fs = new FileStream(savePath, FileMode.Create);
            await vm.UploadImage.CopyToAsync(fs);

            product.PrimaryImage = "uploads/" + fileName;
        }

        await _db.SaveChangesAsync();
        TempData["Toast"] = "Đã cập nhật sản phẩm.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product == null) return NotFound();

        product.IsActive = false;
        await _db.SaveChangesAsync();

        TempData["Toast"] = "Đã ẩn sản phẩm.";
        return RedirectToAction(nameof(Index));
    }
}
