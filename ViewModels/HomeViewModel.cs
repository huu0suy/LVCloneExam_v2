using LVCloneExam.Models;

namespace LVCloneExam.ViewModels;

public class HomeViewModel
{
    public List<Category> WomenCategories { get; set; } = new();
    public List<Category> MenCategories { get; set; } = new();

    public List<Product> GiftingProducts { get; set; } = new();
    public List<Product> MonogramProducts { get; set; } = new();
    public List<Product> DonutsProducts { get; set; } = new();

    // Image 3: "Bộ sưu tập giày LV Sneakerina"
    public List<Product> SneakerinaProducts { get; set; } = new();

    // Banners (image filenames under wwwroot/assets/lv)
    public string BannerMonogram130Image { get; set; } = "WOMEN_BC_MNG_ANNIV_JAN26_7_DI3.webp";
    public string BannerSneakerinaImage { get; set; } = "LV_Sneakerina_HP_Push_Jan26_DI3.webp";
    public string BannerServicesImage { get; set; } = "LV_Gifting_WW_HP_Services_Push_20240425_DII.webp";
}
