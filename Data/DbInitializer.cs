using System.Globalization;
using System.Data;
using LVCloneExam.Models;
using LVCloneExam.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;

namespace LVCloneExam.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var env = services.GetRequiredService<IWebHostEnvironment>();
        await db.Database.EnsureCreatedAsync();

        // Ensure optional tables added after initial EnsureCreated (so the app still
        // runs even when the SQLite file already exists).
        await EnsureExtraTablesAsync(db);

        // Roles
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        await EnsureRoleAsync(roleManager, Roles.Admin);
        await EnsureRoleAsync(roleManager, Roles.Customer);

        // Admin user
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var adminEmail = "admin@demo.com";
        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                FullName = "Admin"
            };
            var created = await userManager.CreateAsync(admin, "Admin@123");
            if (created.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, Roles.Admin);
            }
        }
        else
        {
            if (!await userManager.IsInRoleAsync(admin, Roles.Admin))
                await userManager.AddToRoleAsync(admin, Roles.Admin);
        }

        // Seed Coupons (only if empty)
        if (!await db.Coupons.AnyAsync())
        {
            db.Coupons.AddRange(
                new Coupon
                {
                    Code = "WELCOME10",
                    Type = CouponTypes.Percent,
                    Value = 10,
                    MinSubtotal = 1_000_000m,
                    MaxDiscount = 500_000m,
                    IsActive = true
                },
                new Coupon
                {
                    Code = "FREESHIP",
                    Type = CouponTypes.FreeShip,
                    Value = 0,
                    IsActive = true
                }
            );
            await db.SaveChangesAsync();
        }

        // Seed Categories + Products (only if empty)
        if (!await db.Categories.AnyAsync())
        {
            var categories = new List<Category>
            {
                // Women
                new Category { Name = "Túi xách nữ", Slug = "tui-xach-nu", Group = "Women", ImageFile = "Women_Handbags_VD26_WW_HP_Category_DII.jpg", SortOrder = 1 },
                new Category { Name = "Phụ kiện bằng da cho nữ", Slug = "phu-kien-bang-da-cho-nu", Group = "Women", ImageFile = "anh1.jpg", SortOrder = 2 },
                new Category { Name = "Phụ kiện thời trang cho nữ", Slug = "phu-kien-thoi-trang-cho-nu", Group = "Women", ImageFile = "Women_Accessories_4_VD26_WW_HP_Category_DII.jpg", SortOrder = 3 },
                new Category { Name = "Giày nữ", Slug = "giay-nu", Group = "Women", ImageFile = "Women_Shoes_VD26_WW_HP_Category_DII.jpg", SortOrder = 4 },

                // Men
                new Category { Name = "Túi xách nam", Slug = "tui-xach-nam", Group = "Men", ImageFile = "Men_Bags_2_VD26_WW_HP_Category_DII.jpg", SortOrder = 1 },
                new Category { Name = "Ví và phụ kiện bằng da cho nam", Slug = "vi-va-phu-kien-bang-da-cho-nam", Group = "Men", ImageFile = "Men_WSLG_3_VD26_WW_HP_Category_DII.jpg", SortOrder = 2 },
                new Category { Name = "Phụ kiện thời trang cho nam", Slug = "phu-kien-thoi-trang-cho-nam", Group = "Men", ImageFile = "Men_Accessories_2_VD26_WW_HP_Category_DII.jpg", SortOrder = 3 },
                new Category { Name = "Nước hoa", Slug = "nuoc-hoa", Group = "Men", ImageFile = "Perfumes_VD26_WW_HP_Category_DII.jpg", SortOrder = 4 }
            };

            db.Categories.AddRange(categories);
            await db.SaveChangesAsync();
        }

        if (!await db.Products.AnyAsync())
        {
            var womenBags = await db.Categories.FirstAsync(c => c.Slug == "tui-xach-nu");
            var womenSLG = await db.Categories.FirstAsync(c => c.Slug == "phu-kien-bang-da-cho-nu");
            var womenAcc = await db.Categories.FirstAsync(c => c.Slug == "phu-kien-thoi-trang-cho-nu");
            var womenShoes = await db.Categories.FirstAsync(c => c.Slug == "giay-nu");
            var menBags = await db.Categories.FirstAsync(c => c.Slug == "tui-xach-nam");
            var menSLG = await db.Categories.FirstAsync(c => c.Slug == "vi-va-phu-kien-bang-da-cho-nam");
            var menAcc = await db.Categories.FirstAsync(c => c.Slug == "phu-kien-thoi-trang-cho-nam");
            var perfume = await db.Categories.FirstAsync(c => c.Slug == "nuoc-hoa");

            var products = new List<Product>
            {
                // Valentine gifts (as in screenshot)
                new Product
                {
                    Name = "Túi Neverfull MM",
                    Slug = SlugHelper.Slugify("Túi Neverfull MM"),
                    CategoryId = womenBags.Id,
                    Price = 74500000,
                    PrimaryImage = "louis-vuitton-neverfull-mm--M27521_PM2_Front view.avif",
                    GalleryImages = "",
                    ShortDescription = "Túi tote biểu tượng, linh hoạt cho hàng ngày.",
                    DescriptionHtml = ProductDescriptions.NeverfullMm,
                    IsFeatured = true,
                    CollectionTag = "Gifting",
                    Stock = 10
                },
                new Product
                {
                    Name = "Vòng Cổ LV Confetti",
                    Slug = SlugHelper.Slugify("Vòng Cổ LV Confetti"),
                    CategoryId = womenAcc.Id,
                    Price = 19400000,
                    PrimaryImage = "louis-vuitton-lv-confetti-necklace--M03506_PM2_Front view.avif",
                    GalleryImages = "louis-vuitton-lv-confetti-necklace--M03506_PM1_Cropped worn view.webp",
                    ShortDescription = "Vòng cổ mạ vàng với charm nhiều màu, nổi bật và hiện đại.",
                    DescriptionHtml = ProductDescriptions.ConfettiNecklace,
                    IsFeatured = true,
                    CollectionTag = "Gifting",
                    Stock = 15
                },

                // Women small leather goods (to populate "Phụ kiện bằng da cho nữ")
                new Product
                {
                    Name = "Ví LV Charms Pocket Wallet",
                    Slug = SlugHelper.Slugify("Ví LV Charms Pocket Wallet"),
                    CategoryId = womenSLG.Id,
                    Price = 19800000,
                    PrimaryImage = "louis-vuitton-lv-charms-pocket-wallet--M27680_PM2_Front view.avif",
                    GalleryImages = "",
                    ShortDescription = "Ví nhỏ gọn, họa tiết Monogram – tiện dụng cho thẻ và tiền gấp.",
                    DescriptionHtml = "<p>Thiết kế gọn nhẹ, phù hợp mang theo hằng ngày. Nhiều ngăn thẻ, ngăn tiền và chi tiết kim loại tinh tế.</p>",
                    IsFeatured = false,
                    CollectionTag = "",
                    Stock = 18
                },
                new Product
                {
                    Name = "Nước Hoa Imagination",
                    Slug = SlugHelper.Slugify("Nước Hoa Imagination"),
                    CategoryId = perfume.Id,
                    Price = 9100000,
                    PrimaryImage = "louis-vuitton-imagination--LP0219_PM2_Front view.avif",
                    GalleryImages = "louis-vuitton-imagination--LP0219_PM1_Side view.avif;louis-vuitton-imagination--LP0219_PM1_Interior view.avif",
                    ShortDescription = "Hương thơm tươi mát, thanh lịch – phù hợp cả ngày lẫn đêm.",
                    DescriptionHtml = ProductDescriptions.Imagination,
                    IsFeatured = true,
                    CollectionTag = "Gifting",
                    Stock = 25
                },
                new Product
                {
                    Name = "Ví Đựng Hộ Chiếu",
                    Slug = SlugHelper.Slugify("Ví Đựng Hộ Chiếu"),
                    CategoryId = menSLG.Id,
                    Price = 10200000,
                    PrimaryImage = "louis-vuitton-passport-cover--M27064_PM2_Front view.avif",
                    GalleryImages = "louis-vuitton-passport-cover--M27064_PM1_Side view.avif;louis-vuitton-passport-cover--M27064_PM1_Interior view.avif",
                    ShortDescription = "Bảo vệ hộ chiếu gọn gàng, tinh tế khi di chuyển.",
                    DescriptionHtml = ProductDescriptions.PassportCoverClassic,
                    IsFeatured = true,
                    CollectionTag = "Gifting",
                    Stock = 30
                },

                // Monogram 130 years section
                new Product
                {
                    Name = "Túi Speedy Soft 30 LV x TM",
                    Slug = SlugHelper.Slugify("Túi Speedy Soft 30 LV x TM"),
                    CategoryId = womenBags.Id,
                    Price = 113000000,
                    PrimaryImage = "louis-vuitton-lv-x-tm-speedy-soft-30--M27789_PM2_Front view.avif",
                    GalleryImages = "",
                    ShortDescription = "Phiên bản đặc biệt họa tiết Monogram đa sắc, đậm dấu ấn kỷ niệm.",
                    DescriptionHtml = ProductDescriptions.SpeedySoft30LvxTm,
                    IsFeatured = true,
                    CollectionTag = "Monogram130",
                    Stock = 5
                },
                new Product
                {
                    Name = "Túi Speedy Soft 30",
                    Slug = SlugHelper.Slugify("Túi Speedy Soft 30"),
                    CategoryId = womenBags.Id,
                    Price = 119000000,
                    PrimaryImage = "louis-vuitton-speedy-soft-30--M28149_PM2_Front view.avif",
                    GalleryImages = "",
                    ShortDescription = "Thiết kế mềm mại, phom dáng kinh điển, dễ phối đồ.",
                    DescriptionHtml = ProductDescriptions.SpeedySoft30,
                    IsFeatured = true,
                    CollectionTag = "Monogram130",
                    Stock = 6
                },
                new Product
                {
                    Name = "Túi All In BB LV x TM",
                    Slug = SlugHelper.Slugify("Túi All In BB LV x TM"),
                    CategoryId = womenBags.Id,
                    Price = 77500000,
                    PrimaryImage = "louis-vuitton-lv-x-tm-all-in-bb--M13089_PM2_Front view.avif",
                    GalleryImages = "",
                    ShortDescription = "Túi nhỏ gọn, nổi bật với phối màu Monogram trẻ trung.",
                    DescriptionHtml = ProductDescriptions.AllInBbLvxTm,
                    IsFeatured = true,
                    CollectionTag = "Monogram130",
                    Stock = 8
                },

                // Image 3: Sneakerina (Women shoes)
                new Product
                {
                    Name = "LV Sneakerina Mary Jane",
                    Slug = SlugHelper.Slugify("LV Sneakerina Mary Jane Xanh"),
                    CategoryId = womenShoes.Id,
                    Price = 30500000,
                    PrimaryImage = "louis-vuitton-lv-sneakerina-mary-jane--AVU028MI14_PM2_Front view.avif",
                    GalleryImages = "",
                    ShortDescription = "Giày Sneakerina dáng Mary Jane – phối màu xanh, trẻ trung.",
                    DescriptionHtml = "<p>Thiết kế kết hợp giữa sneaker và Mary Jane, nhẹ và êm chân. Phù hợp đi hằng ngày và dễ phối đồ.</p>",
                    IsFeatured = true,
                    CollectionTag = "Sneakerina",
                    Stock = 10
                },
                new Product
                {
                    Name = "LV Sneakerina Mary Jane",
                    Slug = SlugHelper.Slugify("LV Sneakerina Mary Jane Nâu"),
                    CategoryId = womenShoes.Id,
                    Price = 30500000,
                    PrimaryImage = "louis-vuitton-lv-sneakerina-mary-jane--AVU028MI25_PM2_Front view.avif",
                    GalleryImages = "",
                    ShortDescription = "Giày Sneakerina dáng Mary Jane – phối màu nâu Monogram.",
                    DescriptionHtml = "<p>Phần thân phối họa tiết Monogram, form ôm chân, dễ di chuyển.</p>",
                    IsFeatured = true,
                    CollectionTag = "Sneakerina",
                    Stock = 10
                },
                new Product
                {
                    Name = "LV Sneakerina Mary Jane",
                    Slug = SlugHelper.Slugify("LV Sneakerina Mary Jane Trắng"),
                    CategoryId = womenShoes.Id,
                    Price = 30500000,
                    PrimaryImage = "louis-vuitton-lv-sneakerina-mary-jane--AVU028MI02_PM2_Front view.avif",
                    GalleryImages = "",
                    ShortDescription = "Giày Sneakerina dáng Mary Jane – phối màu trắng thanh lịch.",
                    DescriptionHtml = "<p>Tông trắng dễ phối trang phục, thích hợp phong cách tối giản.</p>",
                    IsFeatured = true,
                    CollectionTag = "Sneakerina",
                    Stock = 10
                },
                new Product
                {
                    Name = "LV Sneakerina Mary Jane",
                    Slug = SlugHelper.Slugify("LV Sneakerina Mary Jane Hồng"),
                    CategoryId = womenShoes.Id,
                    Price = 30500000,
                    PrimaryImage = "louis-vuitton-lv-sneakerina-mary-jane--AVU051MI01_PM2_Front view.avif",
                    GalleryImages = "",
                    ShortDescription = "Giày Sneakerina dáng Mary Jane – phối màu hồng nổi bật.",
                    DescriptionHtml = "<p>Phối màu cá tính, điểm nhấn cho outfit. Đế êm, dễ đi cả ngày.</p>",
                    IsFeatured = true,
                    CollectionTag = "Sneakerina",
                    Stock = 10
                },

                // Monogram Donuts section (Men)
                new Product
                {
                    Name = "Ví Đựng Hộ Chiếu (Monogram Donuts)",
                    Slug = SlugHelper.Slugify("Ví Đựng Hộ Chiếu Monogram Donuts"),
                    CategoryId = menSLG.Id,
                    Price = 13100000,
                    PrimaryImage = "louis-vuitton-passport-cover--M28039_PM2_Front view.avif",
                    GalleryImages = "",
                    ShortDescription = "Bản phối màu vui nhộn lấy cảm hứng từ họa tiết 'donuts'.",
                    DescriptionHtml = ProductDescriptions.PassportCoverDonuts,
                    IsFeatured = true,
                    CollectionTag = "Donuts",
                    Stock = 20
                },
                new Product
                {
                    Name = "Ví Pocket Organizer (Monogram Donuts)",
                    Slug = SlugHelper.Slugify("Ví Pocket Organizer Monogram Donuts"),
                    CategoryId = menSLG.Id,
                    Price = 13700000,
                    PrimaryImage = "louis-vuitton-pocket-organizer--M28282_PM2_Front view.avif",
                    GalleryImages = "",
                    ShortDescription = "Thiết kế mỏng nhẹ, nhiều ngăn – phù hợp thẻ và tiền gấp.",
                    DescriptionHtml = ProductDescriptions.PocketOrganizerDonuts,
                    IsFeatured = true,
                    CollectionTag = "Donuts",
                    Stock = 30
                },
                new Product
                {
                    Name = "Ví Slender (Monogram Donuts)",
                    Slug = SlugHelper.Slugify("Ví Slender Monogram Donuts"),
                    CategoryId = menSLG.Id,
                    Price = 17400000,
                    PrimaryImage = "louis-vuitton-slender-wallet--M28042_PM2_Front view.avif",
                    GalleryImages = "louis-vuitton-slender-wallet--M28042_PM2_Front view (1).avif;louis-vuitton-slender-wallet--M28042_PM2_Front view (2).avif",
                    ShortDescription = "Phom dáng thanh mảnh, vừa tay áo khoác hoặc túi nhỏ.",
                    DescriptionHtml = ProductDescriptions.SlenderDonuts,
                    IsFeatured = true,
                    CollectionTag = "Donuts",
                    Stock = 18
                },
                new Product
                {
                    Name = "Ví Đựng Thẻ Double (Monogram Donuts)",
                    Slug = SlugHelper.Slugify("Ví Đựng Thẻ Double Monogram Donuts"),
                    CategoryId = menSLG.Id,
                    Price = 12000000,
                    PrimaryImage = "louis-vuitton-double-card-holder--M28046_PM2_Front view.avif",
                    GalleryImages = "",
                    ShortDescription = "Nhỏ gọn, tối ưu cho thẻ và tiền mặt mỏng.",
                    DescriptionHtml = ProductDescriptions.DoubleCardHolderDonuts,
                    IsFeatured = true,
                    CollectionTag = "Donuts",
                    Stock = 40
                },

                // Extra (Men bag) for browsing
                new Product
                {
                    Name = "Túi Danube",
                    Slug = SlugHelper.Slugify("Túi Danube"),
                    CategoryId = menBags.Id,
                    Price = 53500000,
                    PrimaryImage = "louis-vuitton-danube--M14013_PM2_Front view.avif",
                    GalleryImages = "louis-vuitton-danube--M14013_PM1_Side view.avif;louis-vuitton-danube--M14013_PM1_Interior view.avif;louis-vuitton-danube--M14013_PM1_Worn view.avif",
                    ShortDescription = "Túi đeo chéo gọn gàng, phù hợp di chuyển hằng ngày.",
                    DescriptionHtml = ProductDescriptions.Danube,
                    IsFeatured = false,
                    CollectionTag = "",
                    Stock = 12
                },
                new Product
                {
                    Name = "Kính râm LV Clash Square",
                    Slug = SlugHelper.Slugify("Kính râm LV Clash Square"),
                    CategoryId = menAcc.Id,
                    Price = 16200000,
                    PrimaryImage = "louis-vuitton-lv-clash-square-sunglasses--Z1579E_PM2_Front view.avif",
                    GalleryImages = "louis-vuitton-lv-clash-square-sunglasses--Z1579E_PM1_Worn view.avif",
                    ShortDescription = "Gọng vuông hiện đại, tạo điểm nhấn mạnh mẽ.",
                    DescriptionHtml = ProductDescriptions.Sunglasses,
                    IsFeatured = false,
                    CollectionTag = "",
                    Stock = 20
                }
            };

            // Ensure unique slugs (in case Vietnamese variants collide)
            foreach (var p in products)
            {
                p.Slug = await EnsureUniqueProductSlugAsync(db, p.Slug);
            }

            db.Products.AddRange(products);
            await db.SaveChangesAsync();
        }
        // Bulk seed extra products from assets (safe to run multiple times)
        await SeedProductsFromAssetsAsync(db, env);

    }

    
    private static async Task SeedProductsFromAssetsAsync(ApplicationDbContext db, IWebHostEnvironment env)
    {
        try
        {
            var assetsDir = Path.Combine(env.WebRootPath, "assets", "lv");
            if (!Directory.Exists(assetsDir)) return;

            var categories = await db.Categories.Where(c => c.IsActive).ToListAsync();
            if (categories.Count == 0) return;

            var catBySlug = categories.ToDictionary(c => c.Slug, c => c.Id);

            int CatId(string slug)
            {
                if (catBySlug.TryGetValue(slug, out var id)) return id;
                return categories[0].Id;
            }

            var existingImages = await db.Products.Select(p => p.PrimaryImage).ToListAsync();
            var existing = new HashSet<string>(existingImages, StringComparer.OrdinalIgnoreCase);

            var files = Directory.EnumerateFiles(assetsDir)
                .Select(Path.GetFileName)
                .Where(f => !string.IsNullOrWhiteSpace(f))
                .Where(f => f!.StartsWith("louis-vuitton-", StringComparison.OrdinalIgnoreCase))
                .Where(f => f!.Contains("PM2_Front view", StringComparison.OrdinalIgnoreCase))
                .Where(f => !f!.Contains("(1)") && !f!.Contains("(2)"))
                .ToList();

            if (files.Count == 0) return;

            var added = 0;

            foreach (var fileName in files!)
            {
                if (existing.Contains(fileName)) continue;

                var (displayName, code) = ParseProductFromFile(fileName);
                var catSlug = DetermineCategorySlug(fileName);
                var name = $"{displayName} ({code})";

                var baseSlug = SlugHelper.Slugify($"{displayName}-{code}");
                var slug = await EnsureUniqueProductSlugAsync(db, baseSlug);

                var price = GuessPrice(catSlug, fileName);
                var stock = GuessStock(fileName);

                db.Products.Add(new Product
                {
                    Name = name,
                    Slug = slug,
                    CategoryId = CatId(catSlug),
                    Price = price,
                    PrimaryImage = fileName,
                    GalleryImages = "",
                    ShortDescription = GuessShortDescription(catSlug),
                    DescriptionHtml = DefaultDescriptionHtml(catSlug),
                    IsFeatured = false,
                    CollectionTag = "",
                    Stock = stock,
                    IsActive = true
                });

                existing.Add(fileName);
                added++;
            }

            if (added > 0)
            {
                await db.SaveChangesAsync();
            }
        }
        catch
        {
            // Avoid breaking startup in constrained exam environments
        }
    }

    private static (string DisplayName, string Code) ParseProductFromFile(string fileName)
    {
        // Format example: louis-vuitton-trocadero-wearable-wallet--M26826_PM2_Front view.avif
        var namePart = fileName;

        if (namePart.StartsWith("louis-vuitton-", StringComparison.OrdinalIgnoreCase))
            namePart = namePart["louis-vuitton-".Length..];

        var parts = namePart.Split(new[] { "--" }, StringSplitOptions.None);
        var slugPart = parts.Length > 0 ? parts[0] : namePart;

        var code = "ITEM";
        if (parts.Length > 1)
        {
            var rest = parts[1];
            var underscore = rest.IndexOf('_');
            code = underscore > 0 ? rest[..underscore] : rest;
        }

        var display = ToTitle(slugPart.Replace("-", " ").Trim());
        display = display.Replace("Lv ", "LV ").Replace(" Lv", " LV");
        return (display, code);
    }

    private static string DetermineCategorySlug(string fileName)
    {
        var f = fileName.ToLowerInvariant();

        // Perfumes
        if (f.Contains("--lp") || f.Contains("imagination") || f.Contains("meteore") || f.Contains("l-immensite") || f.Contains("attrape-reves"))
            return "nuoc-hoa";

        // Shoes
        if (f.Contains("sneakerina") || f.Contains("pump") || f.Contains("mule") || f.Contains("slingback"))
            return "giay-nu";

        // Women fashion accessories
        if (f.Contains("necklace") || f.Contains("earrings") || f.Contains("ring") || f.Contains("bracelet") || f.Contains("bag-charm"))
            return "phu-kien-thoi-trang-cho-nu";

        // Men fashion accessories
        if (f.Contains("sunglasses") || f.Contains("scarf") || f.Contains("cap") || f.Contains("belt") || f.Contains("chain-bracelet"))
            return "phu-kien-thoi-trang-cho-nam";

        // Women small leather goods
        if (f.Contains("lv-charms") || f.Contains("romy-card-holder") || f.Contains("pocket-wallet") || f.Contains("lv-x-tm-card-holder") || f.Contains("--m28039"))
            return "phu-kien-bang-da-cho-nu";

        // Men small leather goods (default for wallets/card holders)
        if (f.Contains("wallet") || f.Contains("card-holder") || f.Contains("passport") || f.Contains("pocket-organizer"))
            return "vi-va-phu-kien-bang-da-cho-nam";

        // Women bags
        if (f.Contains("neverfull") || f.Contains("speedy") || f.Contains("pochette") || f.Contains("nano-noe") || f.Contains("all-in-bb"))
            return "tui-xach-nu";

        // Men bags
        if (f.Contains("keepall") || f.Contains("danube") || f.Contains("messenger") || f.Contains("trunk") || f.Contains("soul-trunk") || f.Contains("nil"))
            return "tui-xach-nam";

        // Fallback
        return "tui-xach-nu";
    }

    private static decimal GuessPrice(string categorySlug, string fileName)
    {
        var h = StableHash(fileName);
        // step 500k
        decimal Step(decimal min, decimal max)
        {
            var step = 500000m;
            var steps = (int)Math.Max(1, Math.Floor((max - min) / step));
            return min + (h % (steps + 1)) * step;
        }

        return categorySlug switch
        {
            "nuoc-hoa" => Step(8900000m, 11900000m),
            "giay-nu" => Step(25000000m, 42000000m),
            "tui-xach-nu" => Step(65000000m, 125000000m),
            "tui-xach-nam" => Step(60000000m, 130000000m),
            "phu-kien-bang-da-cho-nu" => Step(8000000m, 25000000m),
            "vi-va-phu-kien-bang-da-cho-nam" => Step(8000000m, 30000000m),
            "phu-kien-thoi-trang-cho-nu" => Step(7000000m, 25000000m),
            "phu-kien-thoi-trang-cho-nam" => Step(7000000m, 30000000m),
            _ => Step(10000000m, 50000000m)
        };
    }

    private static int GuessStock(string fileName)
    {
        var h = StableHash(fileName);
        return 8 + (h % 30);
    }

    private static int StableHash(string s)
    {
        unchecked
        {
            var hash = 23;
            foreach (var ch in s)
            {
                hash = hash * 31 + ch;
            }
            return Math.Abs(hash);
        }
    }

    private static string GuessShortDescription(string categorySlug) => categorySlug switch
    {
        "nuoc-hoa" => "Hương thơm cao cấp – phong cách Louis Vuitton (demo).",
        "giay-nu" => "Giày cao cấp – êm chân, phù hợp đi hằng ngày (demo).",
        "tui-xach-nu" => "Thiết kế biểu tượng – chất liệu cao cấp (demo).",
        "tui-xach-nam" => "Phom dáng hiện đại – tiện dụng khi di chuyển (demo).",
        "phu-kien-bang-da-cho-nu" => "Ví/SLG nhỏ gọn – tiện lợi cho thẻ và tiền (demo).",
        "vi-va-phu-kien-bang-da-cho-nam" => "Phụ kiện da cao cấp – gọn nhẹ, bền bỉ (demo).",
        "phu-kien-thoi-trang-cho-nu" => "Phụ kiện thời trang – điểm nhấn tinh tế (demo).",
        "phu-kien-thoi-trang-cho-nam" => "Phụ kiện thời trang – hoàn thiện outfit (demo).",
        _ => "Sản phẩm cao cấp (demo)."
    };

    private static string DefaultDescriptionHtml(string categorySlug)
    {
        return """
<h3>Thông tin sản phẩm</h3>
<ul>
  <li>Chất liệu: Cao cấp (demo)</li>
  <li>Thiết kế: Louis Vuitton inspired</li>
  <li>Bảo hành: Theo chính sách cửa hàng (demo)</li>
</ul>

<h3>Điểm nổi bật</h3>
<p>
  Sản phẩm được mô phỏng cho bài thi cuối kỳ. Hình ảnh lấy từ bộ tài nguyên được cung cấp.
</p>

<h3>Bảo quản</h3>
<ul>
  <li>Tránh ẩm và ánh nắng trực tiếp.</li>
  <li>Lau bằng khăn mềm, khô.</li>
</ul>
""";
    }

    private static string ToTitle(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return text;
        var ti = CultureInfo.InvariantCulture.TextInfo;
        return ti.ToTitleCase(text.ToLowerInvariant());
    }

    /// <summary>
    /// This project uses EnsureCreated() for simplicity. When you add new tables later,
    /// existing SQLite files will not be updated. This method creates optional tables
    /// in an idempotent way so the app doesn't crash.
    /// </summary>
    private static async Task EnsureExtraTablesAsync(ApplicationDbContext db)
    {
        // Order status timeline
        await db.Database.ExecuteSqlRawAsync(@"
CREATE TABLE IF NOT EXISTS OrderStatusHistories (
  Id INTEGER PRIMARY KEY AUTOINCREMENT,
  OrderId INTEGER NOT NULL,
  Status TEXT NOT NULL,
  Note TEXT NULL,
  CreatedAt TEXT NOT NULL,
  FOREIGN KEY(OrderId) REFERENCES Orders(Id) ON DELETE CASCADE
);
");

        await db.Database.ExecuteSqlRawAsync(@"
CREATE INDEX IF NOT EXISTS IX_OrderStatusHistories_OrderId
ON OrderStatusHistories(OrderId);
");

        // Registration audit log (incl. failures)
        await db.Database.ExecuteSqlRawAsync(@"
CREATE TABLE IF NOT EXISTS RegistrationAttempts (
  Id INTEGER PRIMARY KEY AUTOINCREMENT,
  UserId TEXT NULL,
  Email TEXT NOT NULL,
  FullName TEXT NULL,
  Phone TEXT NULL,
  IsSuccess INTEGER NOT NULL,
  FailureReasons TEXT NULL,
  CreatedAt TEXT NOT NULL,
  IpAddress TEXT NULL,
  UserAgent TEXT NULL
);
");

        await db.Database.ExecuteSqlRawAsync(@"
CREATE INDEX IF NOT EXISTS IX_RegistrationAttempts_Email
ON RegistrationAttempts(Email);
");

        await db.Database.ExecuteSqlRawAsync(@"
CREATE INDEX IF NOT EXISTS IX_RegistrationAttempts_IsSuccess
ON RegistrationAttempts(IsSuccess);
");

        await db.Database.ExecuteSqlRawAsync(@"
CREATE INDEX IF NOT EXISTS IX_RegistrationAttempts_CreatedAt
ON RegistrationAttempts(CreatedAt);
");

        // ===== Orders: add missing columns (for existing SQLite file) =====
        await AddColumnIfMissingAsync(db, "Orders", "District", "TEXT NULL");
        await AddColumnIfMissingAsync(db, "Orders", "CouponCode", "TEXT NULL");
        await AddColumnIfMissingAsync(db, "Orders", "DiscountAmount", "REAL NOT NULL DEFAULT 0");
        await AddColumnIfMissingAsync(db, "Orders", "StockRestocked", "INTEGER NOT NULL DEFAULT 0");

        // ===== Coupons =====
        await db.Database.ExecuteSqlRawAsync(@"
CREATE TABLE IF NOT EXISTS Coupons (
  Id INTEGER PRIMARY KEY AUTOINCREMENT,
  Code TEXT NOT NULL,
  Type TEXT NOT NULL,
  Value REAL NOT NULL,
  IsActive INTEGER NOT NULL,
  StartsAt TEXT NULL,
  EndsAt TEXT NULL,
  MinSubtotal REAL NULL,
  MaxDiscount REAL NULL,
  UsageLimit INTEGER NULL,
  UsedCount INTEGER NOT NULL
);
");

        await db.Database.ExecuteSqlRawAsync(@"
CREATE UNIQUE INDEX IF NOT EXISTS IX_Coupons_Code
ON Coupons(Code);
");
    }

    private static async Task AddColumnIfMissingAsync(ApplicationDbContext db, string tableName, string columnName, string columnSql)
    {
        await using var conn = db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open) await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = $"PRAGMA table_info({tableName});";
        await using var reader = await cmd.ExecuteReaderAsync();
        var exists = false;
        while (await reader.ReadAsync())
        {
            var name = reader[1]?.ToString();
            if (string.Equals(name, columnName, StringComparison.OrdinalIgnoreCase))
            {
                exists = true;
                break;
            }
        }

        if (!exists)
        {
            await db.Database.ExecuteSqlRawAsync($"ALTER TABLE {tableName} ADD COLUMN {columnName} {columnSql};");
        }
    }

    private static async Task EnsureRoleAsync(RoleManager<IdentityRole> roleManager, string roleName)
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            await roleManager.CreateAsync(new IdentityRole(roleName));
        }
    }

    private static async Task<string> EnsureUniqueProductSlugAsync(ApplicationDbContext db, string baseSlug)
    {
        var slug = baseSlug;
        var i = 2;
        while (await db.Products.AnyAsync(p => p.Slug == slug))
        {
            slug = $"{baseSlug}-{i}";
            i++;
        }
        return slug;
    }
}
