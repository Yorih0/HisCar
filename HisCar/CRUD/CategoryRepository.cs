using System.Text.Json;

public class CategoryRepository
{
    private readonly string _filePath;
    private List<Category> _categories;

    public CategoryRepository(string filePath)
    {
        _filePath = filePath;
        LoadData();
    }

    private void LoadData()
    {
        var json = File.ReadAllText(_filePath);
        _categories = JsonSerializer.Deserialize<List<Category>>(json) ?? new List<Category>();
    }

    private void SaveData()
    {
        var json = JsonSerializer.Serialize(_categories, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_filePath, json);
    }

    public List<Category> GetAll() => _categories.ToList();

    public Category? GetById(int id) => _categories.FirstOrDefault(c => c.Id == id);

    public void Add(Category category)
    {
        category.Id = _categories.Any() ? _categories.Max(c => c.Id) + 1 : 1;
        _categories.Add(category);
        SaveData();
    }

    public void Update(Category category)
    {
        var existing = GetById(category.Id);
        if (existing != null)
        {
            existing.Name = category.Name;
            SaveData();
        }
    }

    public void Delete(int id)
    {
        var category = GetById(id);
        if (category != null)
        {
            _categories.Remove(category);
            SaveData();
        }
    }

    public bool Exists(int id) => _categories.Any(c => c.Id == id);
}