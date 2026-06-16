using System.Text.Json;

public class CommentRepository
{
    private readonly string _filePath;
    private List<Comment> _comments;

    public CommentRepository(string fileName)
    {
        string dataFolder = Path.Combine(AppContext.BaseDirectory, "Data");

        if (!Directory.Exists(dataFolder))
            Directory.CreateDirectory(dataFolder);

        _filePath = Path.Combine(dataFolder, fileName);

        if (!File.Exists(_filePath))
        {
            var defaultComments = CreateDefaultComments();

            File.WriteAllText(
                _filePath,
                JsonSerializer.Serialize(
                    defaultComments,
                    new JsonSerializerOptions
                    {
                        WriteIndented = true,
                        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                    }));
        }

        LoadData();
    }

    private List<Comment> CreateDefaultComments()
    {
        return new List<Comment>
    {
        new Comment
        {
            Id = 1,
            AuthorId = 2,
            MaterialId = 1,

            Content = "Очень интересная статья про Mustang.",

            ParentId = null,

            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,

            IsEdited = false,
            IsApproved = true,

            LikesBy = new List<int> { 1 },
            DisLikesBy = new List<int>()
        },

        new Comment
        {
            Id = 2,
            AuthorId = 1,
            MaterialId = 1,

            Content = "Согласен, одна из лучших моделей Ford.",

            ParentId = 1,

            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,

            IsEdited = false,
            IsApproved = true,

            LikesBy = new List<int>(),
            DisLikesBy = new List<int>()
        },

        new Comment
        {
            Id = 3,
            AuthorId = 2,
            MaterialId = 2,

            Content = "Toyota Supra навсегда останется легендой.",

            ParentId = null,

            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,

            IsEdited = false,
            IsApproved = true,

            LikesBy = new List<int> { 1 },
            DisLikesBy = new List<int>()
        }
    };
    }

    private void LoadData()
    {
        if (!File.Exists(_filePath))
        {
            _comments = new();
            return;
        }

        var json = File.ReadAllText(_filePath);

        _comments =
            JsonSerializer.Deserialize<List<Comment>>(json)
            ?? new List<Comment>();
    }

    private void SaveData()
    {
        var json = JsonSerializer.Serialize(
            _comments,
            new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });

        File.WriteAllText(_filePath, json);
    }

    public List<Comment> GetAll() => _comments.ToList();

    public Comment? GetById(int id) => _comments.FirstOrDefault(c => c.Id == id);

    public List<Comment> GetByMaterialId(int materialId) =>
        _comments.Where(c => c.MaterialId == materialId).ToList();

    public List<Comment> GetByAuthorId(int authorId) =>
        _comments.Where(c => c.AuthorId == authorId).ToList();

    public List<Comment> GetRootComments(int materialId) =>
        _comments.Where(c => c.MaterialId == materialId && c.ParentId == null).ToList();

    public List<Comment> GetReplies(int parentId) =>
        _comments.Where(c => c.ParentId == parentId).ToList();

    public bool Exists(int id) => _comments.Any(c => c.Id == id);

    public int GetCommentsCount(int materialId) => _comments.Count(c =>
            c.MaterialId == materialId &&
            c.IsApproved);

    public List<Comment> GetApprovedComments(int materialId) => _comments
            .Where(c => c.MaterialId == materialId && c.IsApproved)
            .OrderBy(c => c.CreatedAt)
            .ToList();

    public List<Comment> GetPendingComments() => _comments
            .Where(c => !c.IsApproved)
            .ToList();

    public void Add(Comment comment)
    {
        comment.Id = _comments.Any() ? _comments.Max(c => c.Id) + 1 : 1;
        comment.CreatedAt = DateTime.UtcNow;
        comment.UpdatedAt = DateTime.UtcNow;
        _comments.Add(comment);
        SaveData();
    }

    public void Update(Comment comment)
    {
        var existing = GetById(comment.Id);
        if (existing != null)
        {
            existing.Content = comment.Content;
            existing.UpdatedAt = DateTime.UtcNow;
            existing.IsEdited = true;
            SaveData();
        }
    }

    public void Delete(int id)
    {
        var comment = GetById(id);
        if (comment != null)
        {
            var replies = GetReplies(id);
            foreach (var reply in replies)
                Delete(reply.Id);

            _comments.Remove(comment);
            SaveData();
        }
    }

    public void AddLike(int commentId, int userId)
    {
        var comment = GetById(commentId);
        if (comment != null && !comment.LikesBy.Contains(userId))
        {
            comment.LikesBy.Add(userId);
            SaveData();
        }
    }

    public void RemoveLike(int commentId, int userId)
    {
        var comment = GetById(commentId);
        if (comment != null && comment.LikesBy.Contains(userId))
        {
            comment.LikesBy.Remove(userId);
            SaveData();
        }
    }

    public void AddDisLike(int commentId, int userId)
    {
        var comment = GetById(commentId);
        if (comment != null && !comment.DisLikesBy.Contains(userId))
        {
            comment.DisLikesBy.Add(userId);
            SaveData();
        }
    }

    public void RemoveDisLike(int commentId, int userId)
    {
        var comment = GetById(commentId);
        if (comment != null && comment.DisLikesBy.Contains(userId))
        {
            comment.DisLikesBy.Remove(userId);
            SaveData();
        }
    }

    public int GetLikeCount(int commentId)
    {
        var comment = GetById(commentId);
        return comment?.LikesBy.Count ?? 0;
    }

    public int GetDisLikeCount(int commentId)
    {
        var comment = GetById(commentId);
        return comment?.DisLikesBy.Count ?? 0;
    }

    public void Approve(int commentId)
    {
        var comment = GetById(commentId);
        if (comment != null)
        {
            comment.IsApproved = true;
            SaveData();
        }
    }

    public void Reject(int commentId)
    {
        var comment = GetById(commentId);
        if (comment != null)
        {
            comment.IsApproved = false;
            SaveData();
        }
    }
}