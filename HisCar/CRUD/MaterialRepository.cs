using System.Text.Json;

public class MaterialRepository
{
    private readonly string _filePath;
    private List<Material> _materials;

    public MaterialRepository(string fileName)
    {
        string dataFolder = Path.Combine(AppContext.BaseDirectory, "Data");

        if (!Directory.Exists(dataFolder))
            Directory.CreateDirectory(dataFolder);

        _filePath = Path.Combine(dataFolder, fileName);

        if (!File.Exists(_filePath))
        {
            var defaultMaterials = CreateDefaultMaterials();

            File.WriteAllText(
                _filePath,
                JsonSerializer.Serialize(
                    defaultMaterials,
                    new JsonSerializerOptions
                    {
                        WriteIndented = true,
                        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                    }));
        }

        LoadData();
    }

    private List<Material> CreateDefaultMaterials()
    {
        return new List<Material> {
            new Material
            {
                Id = 1,
                TypeId = 1,
                AuthorId = 1,
                CategoryIds = new List<int> { 1, 2 },
                TypebodyId = 1,
                TestId = 0,

                Title = "Ford Mustang Fastback 1967",
                Content = "Легендарный американский маслкар, ставший символом эпохи.",

                ImageUrls = new List<string>
                {
                    "/images/mustang1967.jpg"
                },

                VideoUrls = new List<string>(),

                Status = MaterialStatus.Verified,
                Views = 1240,

                LikesBy = new List<int>(),
                DisLikesBy = new List<int>(),

                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,

                Manufacturer = "Ford",
                Year = 1967,

                TechnicalSpecs = new TechnicalSpecs
                {
                    Engine = "V8 4.7L",
                    Power = "271 л.с.",
                    TopSpeed = "195 км/ч",
                    Weight = "1260 кг"
                },

                Movies = new List<string>
                {
                    "Gone in 60 Seconds"
                }
            },

            new Material
            {
                Id = 2,
                TypeId = 1,
                AuthorId = 2,
                CategoryIds = new List<int> { 4 },
                TypebodyId = 1,
                TestId = 0,

                Title = "Toyota Supra MK4",
                Content = "Автомобиль, ставший культовым благодаря серии фильмов Форсаж.",

                ImageUrls = new List<string>
                {
                    "/images/supra-mk4.jpg"
                },

                VideoUrls = new List<string>(),

                Status = MaterialStatus.Verified,
                Views = 2870,

                LikesBy = new List<int>(),
                DisLikesBy = new List<int>(),


                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,

                Manufacturer = "Toyota",
                Year = 1998,

                TechnicalSpecs = new TechnicalSpecs
                {
                    Engine = "2JZ-GTE 3.0L Twin Turbo",
                    Power = "330 л.с.",
                    TopSpeed = "250 км/ч",
                    Weight = "1560 кг"
                },

                Movies = new List<string>
                {
                    "The Fast and the Furious"
                }
            }
        };
    }

    private void LoadData()
    {
        if (!File.Exists(_filePath))
        {
            _materials = new();
            return;
        }

        var json = File.ReadAllText(_filePath);

        _materials =
            JsonSerializer.Deserialize<List<Material>>(json)
            ?? new List<Material>();
    }

    private void SaveData()
    {
        var json = JsonSerializer.Serialize(
            _materials,
            new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });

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

    public List<Material> GetByStatus(MaterialStatus status) =>
        _materials.Where(m => m.Status == status).ToList();

    public List<Material> GetPending() =>
        _materials.Where(m => m.Status == MaterialStatus.Pending).ToList();

    public List<Material> GetVerified() =>
        _materials.Where(m => m.Status == MaterialStatus.Verified).ToList();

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

    public void AddDislike(int materialId, int userId)
    {
        var material = GetById(materialId);
        if (material != null && !material.DisLikesBy.Contains(userId))
        {
            material.DisLikesBy.Add(userId);
            SaveData();
        }
    }

    public void RemoveDislike(int materialId, int userId)
    {
        var material = GetById(materialId);
        if (material != null && material.DisLikesBy.Contains(userId))
        {
            material.DisLikesBy.Remove(userId);
            SaveData();
        }
    }

    public void Verify(int id)
    {
        var material = GetById(id);
        if (material != null)
        {
            material.Status = MaterialStatus.Verified;
            SaveData();
        }
    }

    public void Reject(int id)
    {
        var material = GetById(id);
        if (material != null)
        {
            material.Status = MaterialStatus.Rejected;
            SaveData();
        }
    }

    public List<Material> GetByManufacturer(string manufacturer) =>
        _materials.Where(m => m.Manufacturer != null &&
                              m.Manufacturer.Contains(manufacturer, StringComparison.OrdinalIgnoreCase)).ToList();

    public List<Material> GetByYearRange(int startYear, int endYear) =>
        _materials.Where(m => m.Year >= startYear && m.Year <= endYear).ToList();
}