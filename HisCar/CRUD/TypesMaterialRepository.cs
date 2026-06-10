using System.Text.Json;

public class TypesMaterialRepository
{
    private readonly string _filePath;
    private List<TypesMaterial> _types;

    public TypesMaterialRepository(string filePath)
    {
        _filePath = filePath;
        LoadData();
    }

    private void LoadData()
    {
        var json = File.ReadAllText(_filePath);
        _types = JsonSerializer.Deserialize<List<TypesMaterial>>(json) ?? new List<TypesMaterial>();
    }

    private void SaveData()
    {
        var json = JsonSerializer.Serialize(_types, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_filePath, json);
    }

    public List<TypesMaterial> GetAll() => _types.ToList();

    public TypesMaterial? GetById(int id) => _types.FirstOrDefault(t => t.Id == id);

    public TypesMaterial? GetByName(string name) =>
        _types.FirstOrDefault(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    public void Add(TypesMaterial type)
    {
        type.Id = _types.Any() ? _types.Max(t => t.Id) + 1 : 1;
        _types.Add(type);
        SaveData();
    }

    public void Update(TypesMaterial type)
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