using LVCloneExam.Data;
using LVCloneExam.Models;
using LVCloneExam.Services;
using LVCloneExam.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LVCloneExam.Controllers;

public class CatalogController : Controller
{
    private readonly ApplicationDbContext _db;

    public CatalogController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Category(string slug)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Slug == slug && c.IsActive);
        if (category == null) return NotFound();

        var products = await _db.Products
            .Where(p => p.CategoryId == category.Id && p.IsActive)
            .OrderByDescending(p => p.IsFeatured)
            .ThenBy(p => p.Name)
            .ToListAsync();

        ViewBag.Category = category;
        return View("Category", products);
    }

    public async Task<IActionResult> Product(string slug)
    {
        var product = await _db.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive);

        if (product == null) return NotFound();

        // Related products
        var related = await _db.Products
            .Where(p => p.IsActive && p.CategoryId == product.CategoryId && p.Id != product.Id)
            .Take(8)
            .ToListAsync();

        ViewBag.Related = related;
        return View("Product", product);
    }

    // ================================
    // Search
    // URL: /search?q=neverfull
    // ================================
    [HttpGet("/search")]
    public async Task<IActionResult> Search(
        string? q,
        int? categoryId,
        decimal? minPrice,
        decimal? maxPrice,
        string? sort,
        int page = 1)
    {
        const int PageSize = 16;
        page = Math.Max(1, page);

        var categories = await _db.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Group)
            .ThenBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .ToListAsync();

        // Base query
        var baseQuery = _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.IsActive);

        if (categoryId.HasValue)
            baseQuery = baseQuery.Where(p => p.CategoryId == categoryId.Value);

        if (minPrice.HasValue)
            baseQuery = baseQuery.Where(p => p.Price >= minPrice.Value);

        if (maxPrice.HasValue)
            baseQuery = baseQuery.Where(p => p.Price <= maxPrice.Value);

        // Pull into memory so we can do VN diacritics-insensitive matching
        var products = await baseQuery.ToListAsync();

        var tokens = SearchText.Tokens(q);

        // Filter
        if (tokens.Length > 0)
        {
            products = products
                .Select(p => new
                {
                    Product = p,
                    Blob = SearchText.Normalize($"{p.Name} {p.ShortDescription} {p.CollectionTag} {p.Slug} {p.PrimaryImage} {p.Category?.Name}")
                })
                .Where(x => SearchText.ContainsAllTokens(x.Blob, tokens))
                .Select(x => x.Product)
                .ToList();
        }

        // Sort
        var sortKey = string.IsNullOrWhiteSpace(sort) ? "relevance" : sort.Trim().ToLowerInvariant();
        products = sortKey switch
        {
            "price_asc" => products.OrderBy(p => p.Price).ThenBy(p => p.Name).ToList(),
            "price_desc" => products.OrderByDescending(p => p.Price).ThenBy(p => p.Name).ToList(),
            "newest" => products.OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Name).ToList(),
            "name" => products.OrderBy(p => p.Name).ToList(),
            _ => OrderByRelevance(products, q)
        };

        var total = products.Count;
        var items = products.Skip((page - 1) * PageSize).Take(PageSize).ToList();

        var vm = new SearchViewModel
        {
            Q = q?.Trim() ?? "",
            CategoryId = categoryId,
            MinPrice = minPrice,
            MaxPrice = maxPrice,
            Sort = sortKey,
            Page = page,
            PageSize = PageSize,
            Total = total,
            Categories = categories,
            Items = items
        };

        return View("Search", vm);
    }

    // Used by the header search modal.
    [HttpGet("/api/search/suggest")]
    public async Task<IActionResult> Suggest(string? term, int limit = 8)
    {
        limit = Math.Clamp(limit, 1, 12);

        var tokens = SearchText.Tokens(term);
        if (tokens.Length == 0) return Json(Array.Empty<object>());

        // Get a reasonable subset first (featured + newest), then filter in memory
        var products = await _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.IsActive)
            .OrderByDescending(p => p.IsFeatured)
            .ThenByDescending(p => p.CreatedAt)
            .Take(400)
            .ToListAsync();

        var matched = products
            .Select(p => new
            {
                Product = p,
                Blob = SearchText.Normalize($"{p.Name} {p.ShortDescription} {p.CollectionTag} {p.Slug} {p.PrimaryImage} {p.Category?.Name}")
            })
            .Where(x => SearchText.ContainsAllTokens(x.Blob, tokens))
            .Select(x => x.Product)
            .Take(limit)
            .ToList();

        var result = matched.Select(p => new
        {
            id = p.Id,
            name = p.Name,
            slug = p.Slug,
            category = p.Category?.Name ?? "",
            image = ImagePath.Resolve(p.PrimaryImage),
            price = p.Price
        });

        return Json(result);
    }

    private static List<Product> OrderByRelevance(List<Product> products, string? q)
    {
        var tokens = SearchText.Tokens(q);
        var nq = SearchText.Normalize(q);

        int Score(Product p)
        {
            var name = SearchText.Normalize(p.Name);
            var cat = SearchText.Normalize(p.Category?.Name);
            var desc = SearchText.Normalize(p.ShortDescription);
            var tag = SearchText.Normalize(p.CollectionTag);
            var code = SearchText.Normalize(p.PrimaryImage);

            var score = 0;

            if (!string.IsNullOrWhiteSpace(nq))
            {
                if (name == nq) score += 200;
                if (name.Contains(nq)) score += 120;
                if (cat.Contains(nq)) score += 35;
                if (desc.Contains(nq)) score += 25;
                if (tag.Contains(nq)) score += 20;
                if (code.Contains(nq)) score += 15;
            }

            foreach (var t in tokens)
            {
                if (name.Contains(t)) score += 22;
                else if (cat.Contains(t)) score += 10;
                else if (desc.Contains(t)) score += 8;
                else if (tag.Contains(t)) score += 7;
                else if (code.Contains(t)) score += 5;
            }

            if (p.IsFeatured) score += 6;
            // A little bias toward newer items (demo feel)
            score += (int)Math.Min(10, (DateTime.UtcNow - p.CreatedAt).TotalDays < 90 ? 6 : 0);

            return score;
        }

        return products
            .Select(p => new { p, s = Score(p) })
            .OrderByDescending(x => x.s)
            .ThenByDescending(x => x.p.IsFeatured)
            .ThenByDescending(x => x.p.CreatedAt)
            .ThenBy(x => x.p.Name)
            .Select(x => x.p)
            .ToList();
    }
}
