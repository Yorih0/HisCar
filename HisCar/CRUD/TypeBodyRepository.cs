using System.Text.Json;

public class TypeBodyRepository
{
    private readonly string _filePath;
    private List<TypeBody> _types;

    public TypeBodyRepository(string filePath)
    {
        _filePath = filePath;
        LoadData();
    }

    private void LoadData()
    {
        var json = File.ReadAllText(_filePath);
        _types = JsonSerializer.Deserialize<List<TypeBody>>(json) ?? new List<TypeBody>();
    }

    private void SaveData()
    {
        var json = JsonSerializer.Serialize(_types, new JsonSerializerOptions { WriteIndented = true });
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