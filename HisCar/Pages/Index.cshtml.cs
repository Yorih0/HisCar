using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HisCar.Pages;

public class IndexModel : PageModel
{
    public string Search { get; set; } = "";

    public int CurrentPage { get; set; } = 3;
    public int TotalPages { get; set; } = 6;

    public List<CategoryDto> Categories { get; set; } = [];
    public List<MaterialDto> Materials { get; set; } = [];

    public void OnGet()
    {
        var _categories = Manager.CategoryRepository.GetAll();
        foreach (var item in _categories)
        {
            Categories.Add(
                new CategoryDto{
                    Id = item.Id,
                    Name = item.Name,
                    Image = item.Image,
                    Count = item.Id+10,
                }
            );
        }

        var _materials = Manager.MaterialRepository.GetByStatus(MaterialStatus.Verified);
        foreach (var item in _materials)
        {
            Materials.Add(
                new MaterialDto
                {
                    Id = item.Id,
                    Title = item.Title,
                    Image = item.Title,
                    Description = item.Content,
                    Type = Manager.TypesMaterialRepository.GetById(item.Id).Name,
                    Views = item.Views,
                    Comments = Manager.CommentRepository.GetCommentsCount(item.Id),
                    Likes = item.LikesBy.Count(),
                    Tags = item.CategoryIds.Select(id => Manager.CategoryRepository.GetById(id).Name).ToList()
                }
            );
        }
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
    public int Comments { get; set; }
    public int Likes { get; set; }

    public List<string> Tags { get; set; } = [];
}