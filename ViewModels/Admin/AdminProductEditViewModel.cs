using System.ComponentModel.DataAnnotations;

namespace LVCloneExam.ViewModels.Admin;

public class AdminProductEditViewModel
{
    public int? Id { get; set; }

    [Required, StringLength(180)]
    public string Name { get; set; } = "";

    [Required]
    public int CategoryId { get; set; }

    [Required]
    public decimal Price { get; set; }

    [StringLength(300)]
    public string? ShortDescription { get; set; }

    public string? DescriptionHtml { get; set; }

    [StringLength(255)]
    public string? PrimaryImage { get; set; }

    /// <summary>Optional: upload new image file (saved to wwwroot/uploads)</summary>
    public IFormFile? UploadImage { get; set; }

    public bool IsFeatured { get; set; }
    public string? CollectionTag { get; set; }

    public int Stock { get; set; } = 0;
    public bool IsActive { get; set; } = true;
}
