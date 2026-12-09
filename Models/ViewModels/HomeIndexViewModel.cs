namespace RhaGo.Models.ViewModels;

public class HomeIndexViewModel
{
    public IReadOnlyList<Category> Categories { get; set; } = [];
    public IReadOnlyList<Product> Products { get; set; } = [];
    public IReadOnlyList<Product> FeaturedProducts { get; set; } = [];
    public int? SelectedCategoryId { get; set; }
    public string? Search { get; set; }
}