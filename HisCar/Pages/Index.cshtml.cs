using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HisCar.Pages;

public class IndexModel : PageModel
{
    private const int PageSize = 9;

    [BindProperty(SupportsGet = true)]
    public int CurrentPage { get; set; } = 1;

    [BindProperty(SupportsGet = true)]
    public string Search { get; set; } = "";

    [BindProperty(SupportsGet = true)]
    public int? CategoryId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string SortBy { get; set; } = "";

    public int TotalPages { get; set; }

    public List<CategoryDto> Categories { get; set; } = [];
    public List<MaterialDto> Materials { get; set; } = [];

    public void OnGet()
    {
        var materials = GetMaterials();

        materials = ApplySearch(materials);
        materials = ApplyCategoryFilter(materials);
        materials = ApplySorting(materials);

        LoadCategories(materials);

        TotalPages = CalculatePages(materials.Count);

        materials = ApplyPagination(materials);

        LoadMaterials(materials);
    }

    private List<Material> GetMaterials()
    {
        return Manager.MaterialRepository
            .GetByStatus(MaterialStatus.Verified)
            .ToList();
    }

    private List<Material> ApplySearch(List<Material> materials)
    {
        if (string.IsNullOrWhiteSpace(Search))
            return materials;

        return materials
            .Where(x => 
                x.Title.Contains(Search,StringComparison.OrdinalIgnoreCase)|| 
                x.Content.Contains(Search, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private List<Material> ApplyCategoryFilter(List<Material> materials)
    {
        if (!CategoryId.HasValue)
            return materials;

        return materials
            .Where(x => x.CategoryIds.Contains(CategoryId.Value))
            .ToList();
    }

    private List<Material> ApplySorting(List<Material> materials)
    {
        return SortBy switch
        {
            "views" => materials.OrderByDescending(x => x.Views).ToList(),
            "likes" => materials.OrderByDescending(x => x.LikesBy.Count()).ToList(),
            "new" => materials.OrderByDescending(x => x.CreatedAt).ToList(),
            _ => materials
        };
    }

    private int CalculatePages(int count)
    {
        var pages = (int)Math.Ceiling(count / (double)PageSize);

        if (CurrentPage < 1)
            CurrentPage = 1;

        if (pages > 0 && CurrentPage > pages)
            CurrentPage = pages;

        return pages;
    }

    private List<Material> ApplyPagination(List<Material> materials)
    {
        return materials
            .Skip((CurrentPage - 1) * PageSize)
            .Take(PageSize)
            .ToList();
    }

    private void LoadMaterials(List<Material> materials)
    {
        Materials.Clear();

        foreach (var item in materials)
        {
            Materials.Add(new MaterialDto
            {
                Id = item.Id,
                Title = item.Title,
                Image = item.ImageUrls.FirstOrDefault() ?? "",
                Description = item.Content,
                Type = Manager.TypesMaterialRepository.GetById(item.TypeId).Name,
                Views = item.Views,
                Likes = item.LikesBy.Count(),
                DisLikes = item.DisLikesBy.Count(),
                Tags = item.CategoryIds
                    .Select(id => Manager.CategoryRepository
                    .GetById(id).Name)
                    .ToList()
            });
        }
    }

    private void LoadCategories(List<Material> materials)
    {
        Categories.Clear();

        var categories = Manager.CategoryRepository.GetAll();

        foreach (var item in categories)
        {
            Categories.Add(new CategoryDto
            {
                Id = item.Id,
                Name = item.Name,
                Image = item.Image,
                Count = materials.Count(x => x.CategoryIds.Contains(item.Id))
            });
        }
    }

    public IActionResult OnPostOpenMaterial(int materialId)
    {   
        Manager.MaterialRepository.IncrementViews(materialId);
        return RedirectToPage("/Material", new { id = materialId });
    }
}

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Count { get; set; }
    public string Image { get; set; } = "";
}

public class MaterialDto
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Image { get; set; } = "";
    public string Description { get; set; } = "";
    public string Type { get; set; } = "";
    public int Views { get; set; }
    public int Likes { get; set; }
    public int DisLikes { get; set; }

    public List<string> Tags { get; set; } = [];
}