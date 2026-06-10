using System.Text.Json;

public class MaterialRepository
{
    private readonly string _filePath;
    private List<Material> _materials;

    public MaterialRepository(string filePath)
    {
        _filePath = filePath;
        LoadData();
    }

    private void LoadData()
    {
        var json = File.ReadAllText(_filePath);
        _materials = JsonSerializer.Deserialize<List<Material>>(json) ?? new List<Material>();
    }

    private void SaveData()
    {
        var json = JsonSerializer.Serialize(_materials, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_filePath, json);
    }

    public List<Material> GetAll() => _materials.ToList();

    public Material? GetById(int id) => _materials.FirstOrDefault(m => m.Id == id);

    public List<Material> GetByTypeId(int typeId) =>
        _materials.Where(m => m.TypeId == typeId).ToList();

    public List<Material> GetByCategoryId(int categoryId) =>
        _materials.Where(m => m.CategoryIds.Contains(categoryId)).ToList();

    public List<Material> GetByAuthorId(int authorId) =>
        _materials.Where(m => m.AuthorId == authorId).ToList();

    public List<Material> GetByStatus(string status) =>
        _materials.Where(m => m.Status == status).ToList();

    public List<Material> GetPending() =>
        _materials.Where(m => m.Status == "pending").ToList();

    public List<Material> GetVerified() =>
        _materials.Where(m => m.Status == "verified").ToList();

    public List<Material> GetMostViewed(int count = 10) =>
        _materials.OrderByDescending(m => m.Views).Take(count).ToList();

    public List<Material> GetLatest(int count = 10) =>
        _materials.OrderByDescending(m => m.CreatedAt).Take(count).ToList();

    public List<Material> Search(string searchTerm) =>
        _materials.Where(m => m.Title.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                              m.Content.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)).ToList();

    public void Add(Material material)
    {
        material.Id = _materials.Any() ? _materials.Max(m => m.Id) + 1 : 1;
        material.CreatedAt = DateTime.UtcNow;
        material.UpdatedAt = DateTime.UtcNow;
        material.Views = 0;
        material.LikesBy = new List<int>();
        _materials.Add(material);
        SaveData();
    }

    public void Update(Material material)
    {
        var existing = GetById(material.Id);
        if (existing != null)
        {
            existing.TypeId = material.TypeId;
            existing.CategoryIds = material.CategoryIds;
            existing.TypebodyId = material.TypebodyId;
            existing.Title = material.Title;
            existing.Content = material.Content;
            existing.ImageUrls = material.ImageUrls;
            existing.VideoUrls = material.VideoUrls;
            existing.Status = material.Status;
            existing.UpdatedAt = DateTime.UtcNow;

            // Автомобильные поля
            existing.Manufacturer = material.Manufacturer;
            existing.Year = material.Year;
            existing.TechnicalSpecs = material.TechnicalSpecs;
            existing.Movies = material.Movies;

            SaveData();
        }
    }

    public void Delete(int id)
    {
        var material = GetById(id);
        if (material != null)
        {
            _materials.Remove(material);
            SaveData();
        }
    }

    public void IncrementViews(int id)
    {
        var material = GetById(id);
        if (material != null)
        {
            material.Views++;
            SaveData();
        }
    }

    public void AddLike(int materialId, int userId)
    {
        var material = GetById(materialId);
        if (material != null && !material.LikesBy.Contains(userId))
        {
            material.LikesBy.Add(userId);
            SaveData();
        }
    }

    public void RemoveLike(int materialId, int userId)
    {
        var material = GetById(materialId);
        if (material != null && material.LikesBy.Contains(userId))
        {
            material.LikesBy.Remove(userId);
            SaveData();
        }
    }

    public void Verify(int id)
    {
        var material = GetById(id);
        if (material != null)
        {
            material.Status = "verified";
            SaveData();
        }
    }

    public void Reject(int id)
    {
        var material = GetById(id);
        if (material != null)
        {
            material.Status = "rejected";
            SaveData();
        }
    }

    public List<Material> GetByManufacturer(string manufacturer) =>
        _materials.Where(m => m.Manufacturer != null &&
                              m.Manufacturer.Contains(manufacturer, StringComparison.OrdinalIgnoreCase)).ToList();

    public List<Material> GetByYearRange(int startYear, int endYear) =>
        _materials.Where(m => m.Year >= startYear && m.Year <= endYear).ToList();
}