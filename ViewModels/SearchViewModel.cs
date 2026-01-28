using LVCloneExam.Models;

namespace LVCloneExam.ViewModels;

public class SearchViewModel
{
    public string Q { get; set; } = "";

    public int? CategoryId { get; set; }

    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }

    /// <summary>
    /// relevance | newest | price_asc | price_desc | name
    /// </summary>
    public string Sort { get; set; } = "relevance";

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 16;
    public int Total { get; set; } = 0;

    public List<Category> Categories { get; set; } = new();
    public List<Product> Items { get; set; } = new();
}
