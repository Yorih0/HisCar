using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HisCar.Pages;

public class MaterialModel : PageModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Views { get; set; }
    public int Likes { get; set; }
    public int Dislikes { get; set; }
    public List<string> Tags { get; set; } = new();
    public Dictionary<string, string> Specifications { get; set; } = new();
    public List<string> ImageUrls { get; set; } = new();
    public List<CommentDto> Comments { get; set; } = new();
    public int CommentsCount { get; set; }

    public int UserId { get; set; }
    public int UserLiked { get; set; }
    public List<int> UserLikedComments { get; set; } = new List<int>();
    public List<int> UserDislikedComments { get; set; } = new List<int>();

    public bool IsFavorite { get; set; }

    public int TestId { get; set; }

    [TempData]
    public string? PopupMessage { get; set; }

    public IActionResult OnGet(int id)
    {
        LoadMaterialData(id);

        return Page();
    }
    private void LoadMaterialData(int id)
    {
        UserId = GetCurrentUserId();

        var material = Manager.MaterialRepository.GetById(id);

        Id = material.Id;
        Title = material.Title;
        Description = material.Content;
        Views = material.Views;
        Likes = material.LikesBy?.Count() ?? 0;
        Dislikes = material.DisLikesBy?.Count() ?? 0;
        ImageUrls = material.ImageUrls ?? new List<string>();

        Tags = new List<string>();
        var Status = material.Status;
        if(Status == MaterialStatus.Pending)
        {
            Tags.Add("На модерации");
        } else if (Status == MaterialStatus.Rejected)
        {
            Tags.Add("Отклонено");
        }
        var video = material.VideoUrls.FirstOrDefault();
        if(video != null)
        {
            Tags.Add(video);
        }
        
        if (!string.IsNullOrEmpty(material.Manufacturer)) Tags.Add(material.Manufacturer);
        if (material.Year.HasValue) Tags.Add(material.Year.Value.ToString());
        foreach (var categoryId in material.CategoryIds ?? new List<int>())
        {
            var category = Manager.CategoryRepository.GetById(categoryId);
            if (category != null) Tags.Add(category.Name);
        }

        Specifications = new Dictionary<string, string>();
        if (material.TechnicalSpecs != null)
        {
            if (!string.IsNullOrEmpty(material.TechnicalSpecs.Engine)) Specifications["Двигатель"] = material.TechnicalSpecs.Engine;
            if (!string.IsNullOrEmpty(material.TechnicalSpecs.Power)) Specifications["Мощность"] = material.TechnicalSpecs.Power;
            if (!string.IsNullOrEmpty(material.TechnicalSpecs.TopSpeed)) Specifications["Макс. скорость"] = material.TechnicalSpecs.TopSpeed;
            if (!string.IsNullOrEmpty(material.TechnicalSpecs.Weight)) Specifications["Вес"] = material.TechnicalSpecs.Weight;
        }

        if (material.LikesBy != null && material.LikesBy.Contains(UserId)) UserLiked = 1;
        else if (material.DisLikesBy != null && material.DisLikesBy.Contains(UserId)) UserLiked = -1;
        else UserLiked = 0;


        // Загружаем одобренные комментарии и строим древовидную структуру (многоуровневые ответы)
        var approvedComments = Manager.CommentRepository.GetApprovedComments(id);

        // Сначала создаём DTO для всех одобренных комментариев
        var dtoMap = approvedComments.ToDictionary(
            c => c.Id,
            c => new CommentDto
            {
                Id = c.Id,
                ParentId = c.ParentId,
                Author = Manager.UserRepository.GetById(c.AuthorId)?.Login ?? "Аноним",
                Text = c.Content,
                Date = c.CreatedAt,
                Likes = c.LikesBy?.Count() ?? 0,
                Dislikes = c.DisLikesBy?.Count() ?? 0,
                AvatarId = Math.Abs(c.Id % 70) + 1,
                Replies = new List<CommentDto>()
            });

        // Собираем дерево
        var roots = new List<CommentDto>();
        foreach (var dto in dtoMap.Values.OrderBy(d => d.Date))
        {
            if (dto.ParentId.HasValue && dtoMap.ContainsKey(dto.ParentId.Value))
            {
                dtoMap[dto.ParentId.Value].Replies.Add(dto);
            }
            else
            {
                roots.Add(dto);
            }
        }

        Comments = roots;

        // Списки реакций пользователя (по всем комментариям, включая непоказанные)
        var allComments = Manager.CommentRepository.GetByMaterialId(id);
        UserLikedComments = allComments.Where(x => x.LikesBy != null && x.LikesBy.Contains(UserId)).Select(x => x.Id).ToList();
        UserDislikedComments = allComments.Where(x => x.DisLikesBy != null && x.DisLikesBy.Contains(UserId)).Select(x => x.Id).ToList();

        CommentsCount = Manager.CommentRepository.GetCommentsCount(id);

        if(UserId!=0)
        {
            var user = Manager.UserRepository.GetById(UserId);
            IsFavorite = user.Favorites.Contains(Id);
        }

        TestId = Manager.TestRepository.GetByMaterialId(id)?.FirstOrDefault()?.Id ?? 0;

        return;
    }

    public IActionResult OnPostOpenTest(int TestId)
    {
        if(TestId == 0)
        {
            return NotFound();
        }
        return RedirectToPage("/TakeTest",new { id = TestId});
    }

    public IActionResult OnPostToggleFavorite(int materialId)
    {
        var userId = GetCurrentUserId();

        if (userId == 0)
        {
            PopupMessage = "Нужно зарегистрироваться чтобы добавлять в избранное";
            return RedirectToPage(new { id = materialId });
        }

        var user = Manager.UserRepository.GetById(userId);
        var material = Manager.MaterialRepository.GetById(materialId);

        if (material == null)
        {
            PopupMessage = "Материал не найден";
            return RedirectToPage(new { id = materialId });
        }

        if (user.Favorites.Contains(materialId))
        {
            user.Favorites.Remove(materialId);
            Manager.UserRepository.Update(user);
        }
        else
        {
            user.Favorites.Add(materialId);
            Manager.UserRepository.Update(user);
        }

        return RedirectToPage(new { id = materialId });
    }

    public IActionResult OnPostToggleLike(int materialId)
    {
        LoadMaterialData(materialId);
        if (UserId == 0)
        {
            PopupMessage = "Нужно зарегистрироваться что бы оставлять реакции";
            return RedirectToPage(new { id = materialId });
        }

        var material = Manager.MaterialRepository.GetById(materialId);

        var hasLiked = material.LikesBy.Contains(UserId);
        var hasDisliked = material.DisLikesBy.Contains(UserId);

        if (hasLiked || hasDisliked)
        {
            Manager.MaterialRepository.RemoveLike(materialId, UserId);
        }
        else
        {
            Manager.MaterialRepository.AddLike(materialId, UserId);
        }

        return RedirectToPage(new { id = materialId });
    }

    public IActionResult OnPostAddComment(AddCommentRequest request)
    {
        LoadMaterialData(request.MaterialId);

        if (UserId == 0)
        {
            PopupMessage = "Нужно зарегистрироваться чтобы оставлять комментарии";
            return RedirectToPage(new { id = request.MaterialId });
        }

        if (string.IsNullOrWhiteSpace(request.Text))
        {
            PopupMessage = "Текст комментария не может быть пустым";
            return RedirectToPage(new { id = request.MaterialId });
        }

        var comment = new Comment
        {
            AuthorId = UserId,
            MaterialId = request.MaterialId,
            Content = request.Text.Trim(),
            ParentId = null,
            IsApproved = false // новые комментарии требуют модерации
        };

        Manager.CommentRepository.Add(comment);

        PopupMessage = "Комментарий отправлен на модерацию";
        return RedirectToPage(new { id = request.MaterialId });
    }

    public IActionResult OnPostAddReply(AddReplyRequest request)
    {
        LoadMaterialData(request.MaterialId);

        if (UserId == 0)
        {
            PopupMessage = "Нужно зарегистрироваться чтобы оставлять ответы";
            return RedirectToPage(new { id = request.MaterialId });
        }

        if (string.IsNullOrWhiteSpace(request.Text))
        {
            PopupMessage = "Текст ответа не может быть пустым";
            return RedirectToPage(new { id = request.MaterialId });
        }

        var parent = Manager.CommentRepository.GetById(request.ParentId);
        if (parent == null || parent.MaterialId != request.MaterialId)
        {
            PopupMessage = "Родительский комментарий не найден";
            return RedirectToPage(new { id = request.MaterialId });
        }

        var reply = new Comment
        {
            AuthorId = UserId,
            MaterialId = request.MaterialId,
            Content = request.Text.Trim(),
            ParentId = request.ParentId,
            IsApproved = false // ответы также требуют модерации
        };

        Manager.CommentRepository.Add(reply);

        PopupMessage = "Ответ отправлен на модерацию";
        return RedirectToPage(new { id = request.MaterialId });
    }


    public IActionResult OnPostToggleDislike(int materialId)
    {
        LoadMaterialData(materialId);
        if (UserId == 0)
        {
            PopupMessage = "Нужно зарегистрироваться что бы оставлять реакции";
            return RedirectToPage(new { id = materialId });
        }

        var material = Manager.MaterialRepository.GetById(materialId);

        var hasLiked = material.LikesBy.Contains(UserId);
        var hasDisliked = material.DisLikesBy.Contains(UserId);

        if (hasDisliked || hasLiked)
        {
            Manager.MaterialRepository.RemoveDislike(materialId, UserId);
        }
        else
        {
            Manager.MaterialRepository.AddDislike(materialId, UserId);
        }

        return RedirectToPage(new { id = materialId });
    }

    public IActionResult OnPostToggleLikeComment(int commentId, int materialId)
    {
        LoadMaterialData(materialId);
        if (UserId == 0)
        {
            PopupMessage = "Нужно зарегистрироваться чтобы оставлять реакции";
            return RedirectToPage(new { id = materialId });
        }

        var comment = Manager.CommentRepository.GetById(commentId);

        if (comment == null)
        {
            PopupMessage = "Комментарий не найден";
            return RedirectToPage(new { id = materialId });
        }

        var hasLiked = comment.LikesBy.Contains(UserId);
        var hasDisliked = comment.DisLikesBy.Contains(UserId);

        if (hasLiked)
        {
            Manager.CommentRepository.RemoveLike(commentId, UserId);
        }
        else
        {
            if (hasDisliked)
            {
                Manager.CommentRepository.RemoveDisLike(commentId, UserId);
            }
            Manager.CommentRepository.AddLike(commentId, UserId);
        }

        return RedirectToPage(new { id = materialId });
    }

    public IActionResult OnPostToggleDislikeComment(int commentId, int materialId)
    {
        LoadMaterialData(materialId);
        if (UserId == 0)
        {
            PopupMessage = "Нужно зарегистрироваться чтобы оставлять реакции";
            return RedirectToPage(new { id = materialId });
        }

        var comment = Manager.CommentRepository.GetById(commentId);

        if (comment == null)
        {
            PopupMessage = "Комментарий не найден";
            return RedirectToPage(new { id = materialId });
        }

        var hasLiked = comment.LikesBy.Contains(UserId);
        var hasDisliked = comment.DisLikesBy.Contains(UserId);

        if (hasDisliked)
        {
            Manager.CommentRepository.RemoveDisLike(commentId, UserId);
        }
        else
        {
            if (hasLiked)
            {
                Manager.CommentRepository.RemoveLike(commentId, UserId);
            }
            Manager.CommentRepository.AddDisLike(commentId, UserId);
        }

        return RedirectToPage(new { id = materialId });
    }

    private int GetCurrentUserId()
    {
        string? token = Request.Cookies["jwt"];
        if (Manager.JwtService.GetUserId(token) is int userId)
            return userId;
        return 0;
    }
}

public class CommentDto
{
    public int Id { get; set; }
    public int? ParentId { get; set; }
    public string Author { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public int Likes { get; set; }
    public int Dislikes { get; set; }
    public int AvatarId { get; set; }
    public List<CommentDto> Replies { get; set; } = new();
}

public class AddCommentRequest
{
    public int MaterialId { get; set; }
    public string Text { get; set; } = string.Empty;
}

public class AddReplyRequest
{
    public int MaterialId { get; set; }
    public int ParentId { get; set; }
    public string Text { get; set; } = string.Empty;
}
