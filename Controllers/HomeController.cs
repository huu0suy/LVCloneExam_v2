using LVCloneExam.Data;
using LVCloneExam.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LVCloneExam.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var vm = new HomeViewModel
        {
            WomenCategories = await _db.Categories
                .Where(c => c.IsActive && c.Group == "Women")
                .OrderBy(c => c.SortOrder)
                .ToListAsync(),

            MenCategories = await _db.Categories
                .Where(c => c.IsActive && c.Group == "Men")
                .OrderBy(c => c.SortOrder)
                .ToListAsync(),

            GiftingProducts = await _db.Products
                .Where(p => p.IsActive && p.CollectionTag == "Gifting")
                .OrderByDescending(p => p.IsFeatured)
                .Take(4)
                .ToListAsync(),

            MonogramProducts = await _db.Products
                .Where(p => p.IsActive && p.CollectionTag == "Monogram130")
                .Take(4)
                .ToListAsync(),

            DonutsProducts = await _db.Products
                .Where(p => p.IsActive && p.CollectionTag == "Donuts")
                .Take(4)
                .ToListAsync(),

            // Image 3: Sneakerina section
            SneakerinaProducts = await _db.Products
                .Where(p => p.IsActive && p.CollectionTag == "Sneakerina")
                .Take(4)
                .ToListAsync(),
        };

        return View(vm);
    }

    public IActionResult Error()
    {
        return View();
    }
}
