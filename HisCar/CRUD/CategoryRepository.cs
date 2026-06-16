using System.Text.Json;

public class CategoryRepository
{
    private readonly string _filePath;
    private List<Category> _categories = new();

    public CategoryRepository(string fileName)
    {
        string dataFolder = Path.Combine(AppContext.BaseDirectory, "Data");

        if (!Directory.Exists(dataFolder))
            Directory.CreateDirectory(dataFolder);

        _filePath = Path.Combine(dataFolder, fileName);

        if (!File.Exists(_filePath))
        {
            var defaultCategories = CreateDefaultCategories();

            File.WriteAllText(
                _filePath,
                JsonSerializer.Serialize(
                    defaultCategories,
                    new JsonSerializerOptions
                    {
                        WriteIndented = true,
                        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                    }));
        }

        LoadData();
    }

    private List<Category> CreateDefaultCategories()
    {
        return new List<Category>
        {
            new()
            {
                Id = 1,
                Name = "Необычные",
                Image = "https://c.animaapp.com/3bzwzR9H/img/---------1@2x.png"
            },
            new()
            {
                Id = 2,
                Name = "Провальные",
                Image = "https://c.animaapp.com/EBE1cRbq/img/---------12@2x.png"
            },
            new()
            {
                Id = 3,
                Name = "Из кино",
                Image = "https://c.animaapp.com/EBE1cRbq/img/---------14@2x.png"
            },
            new()
            {
                Id = 4,
                Name = "Новости",
                Image = "https://c.animaapp.com/EBE1cRbq/img/---------16@2x.png"
            },
            new()
            {
                Id = 5,
                Name = "События",
                Image = "https://c.animaapp.com/EBE1cRbq/img/---------18@2x.png"
            }
        };
    }

    private void LoadData()
    {
        var json = File.ReadAllText(_filePath);

        _categories =
            JsonSerializer.Deserialize<List<Category>>(json)
            ?? new List<Category>();
    }

    private void SaveData()
    {
        var json = JsonSerializer.Serialize(
            _categories,
            new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });

        File.WriteAllText(_filePath, json);
    }

    public List<Category> GetAll() => _categories.ToList();

    public Category? GetById(int id)
    {
        return _categories.FirstOrDefault(c => c.Id == id);
    }

    public Category? GetByName(string name)
    {
        return _categories.FirstOrDefault(c =>
            c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    public void Add(Category category)
    {
        category.Id =
            _categories.Any()
                ? _categories.Max(c => c.Id) + 1
                : 1;

        _categories.Add(category);

        SaveData();
    }

    public void Update(Category category)
    {
        var existing = GetById(category.Id);

        if (existing == null)
            return;

        existing.Name = category.Name;
        existing.Image = category.Image;

        SaveData();
    }

    public void Delete(int id)
    {
        var category = GetById(id);

        if (category == null)
            return;

        _categories.Remove(category);

        SaveData();
    }

    public bool Exists(int id)
    {
        return _categories.Any(c => c.Id == id);
    }

    public bool Exists(string name)
    {
        return _categories.Any(c =>
            c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }
}