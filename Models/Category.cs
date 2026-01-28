using System.ComponentModel.DataAnnotations;

namespace LVCloneExam.Models;

public class Category
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = "";

    [Required, StringLength(160)]
    public string Slug { get; set; } = "";

    /// <summary>
    /// "Women" | "Men" | other (for homepage grouping)
    /// </summary>
    [StringLength(50)]
    public string Group { get; set; } = "";

    /// <summary>
    /// Image file stored in wwwroot/assets/lv
    /// </summary>
    [StringLength(255)]
    public string? ImageFile { get; set; }

    public int SortOrder { get; set; } = 0;

    public bool IsActive { get; set; } = true;

    public List<Product> Products { get; set; } = new();
}
