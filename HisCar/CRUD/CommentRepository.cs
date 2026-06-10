using System.Text.Json;

public class CommentRepository
{
    private readonly string _filePath;
    private List<Comment> _comments;

    public CommentRepository(string filePath)
    {
        _filePath = filePath;
        LoadData();
    }

    private void LoadData()
    {
        var json = File.ReadAllText(_filePath);
        _comments = JsonSerializer.Deserialize<List<Comment>>(json) ?? new List<Comment>();
    }

    private void SaveData()
    {
        var json = JsonSerializer.Serialize(_comments, new JsonSerializerOptions { WriteIndented = true });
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
            // Удаляем все дочерние комментарии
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

    public int GetLikeCount(int commentId)
    {
        var comment = GetById(commentId);
        return comment?.LikesBy.Count ?? 0;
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
}