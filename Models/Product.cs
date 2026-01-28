using System.ComponentModel.DataAnnotations;

namespace LVCloneExam.Models;

public class Product
{
    public int Id { get; set; }

    [Required, StringLength(180)]
    public string Name { get; set; } = "";

    [Required, StringLength(220)]
    public string Slug { get; set; } = "";

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public decimal Price { get; set; }

    /// <summary>
    /// Primary image filename located at wwwroot/assets/lv
    /// </summary>
    [StringLength(255)]
    public string PrimaryImage { get; set; } = "";

    /// <summary>
    /// Semicolon-separated list of filenames in wwwroot/assets/lv
    /// </summary>
    public string? GalleryImages { get; set; }

    [StringLength(300)]
    public string? ShortDescription { get; set; }

    public string? DescriptionHtml { get; set; }

    public bool IsFeatured { get; set; } = false;

    /// <summary>
    /// Used for homepage sections: "Gifting", "Monogram130", "Donuts"
    /// </summary>
    [StringLength(80)]
    public string? CollectionTag { get; set; }

    public int Stock { get; set; } = 0;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
