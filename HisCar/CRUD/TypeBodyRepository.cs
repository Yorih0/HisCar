using System.Text.Json;

public class TypeBodyRepository
{
    private readonly string _filePath;
    private List<TypeBody> _types;

    public TypeBodyRepository(string fileName)
    {
        string dataFolder = Path.Combine(AppContext.BaseDirectory, "Data");

        if (!Directory.Exists(dataFolder))
            Directory.CreateDirectory(dataFolder);

        _filePath = Path.Combine(dataFolder, fileName);

        if (!File.Exists(_filePath))
        {
            var defaultTypes = CreateDefaultTypes();
            File.WriteAllText(_filePath, JsonSerializer.Serialize(defaultTypes,
                new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        }

        LoadData();
    }

    private List<TypeBody> CreateDefaultTypes()
    {
        return new List<TypeBody>
        {
            new TypeBody { Id = 1, Name = "Купе" },
            new TypeBody { Id = 2, Name = "Седан" },
            new TypeBody { Id = 3, Name = "Хэтчбек" },
            new TypeBody { Id = 4, Name = "Универсал" },
            new TypeBody { Id = 5, Name = "Внедорожник" },
            new TypeBody { Id = 6, Name = "Кроссовер" },
            new TypeBody { Id = 7, Name = "Пикап" },
            new TypeBody { Id = 8, Name = "Минивэн" },
            new TypeBody { Id = 9, Name = "Кабриолет" },
            new TypeBody { Id = 10, Name = "Лифтбек" }
        };
    }

    private void LoadData()
    {
        var json = File.ReadAllText(_filePath);
        _types = JsonSerializer.Deserialize<List<TypeBody>>(json) ?? new List<TypeBody>();
    }

    private void SaveData()
    {
        var json = JsonSerializer.Serialize(_types, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });
        File.WriteAllText(_filePath, json);
    }

    public List<TypeBody> GetAll() => _types.ToList();

    public TypeBody? GetById(int id) => _types.FirstOrDefault(t => t.Id == id);

    public TypeBody? GetByName(string name) =>
        _types.FirstOrDefault(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    public void Add(TypeBody type)
    {
        type.Id = _types.Any() ? _types.Max(t => t.Id) + 1 : 1;
        _types.Add(type);
        SaveData();
    }

    public void Update(TypeBody type)
    {
        var existing = GetById(type.Id);
        if (existing != null)
        {
            existing.Name = type.Name;
            SaveData();
        }
    }

    public void Delete(int id)
    {
        var type = GetById(id);
        if (type != null)
        {
            _types.Remove(type);
            SaveData();
        }
    }
}