using CheburChat.Donain;
using CheburChat.Application.Interfaces;
using CheburChat.Application.DTOs;
using CheburChat.Application.DTOs.Post;
using Microsoft.EntityFrameworkCore;
using FluentValidation;

namespace CheburChat.Application.Services
{
    public class PostService
    {
        private readonly IChChatDbContext _context;
        private readonly IValidator<Post> _validator;

        public PostService(IChChatDbContext context, IValidator<Post> validator)
        {
            _context = context;
            _validator = validator;
        }

        // ===== СОЗДАНИЕ ПОСТА =====
        public async Task<PostResponseDto> CreatePostAsync(string username, CreatePostDto dto)
        {
            var post = new Post
            {
                Username = username,
                Content = dto.Content,
                Image = dto.Image,
                Video = dto.Video
            };

            // Валидация
            var validationResult = await _validator.ValidateAsync(post);
            if (!validationResult.IsValid)
            {
                throw new ValidationException(validationResult.Errors);
            }

            await _context.Posts.AddAsync(post);
            await _context.SaveChangesAsync();

            return await MapToResponseDto(post);
        }

        // ===== ПОЛУЧИТЬ ВСЕ ПОСТЫ =====
        public async Task<List<PostResponseDto>> GetAllPostsAsync(string currentUser, string sort = "recent")
        {
            var query = _context.Posts.AsQueryable();

            // Сортировка
            query = sort switch
            {
                "recent" => query.OrderByDescending(p => p.CreateTime),
                "popular" => query.OrderByDescending(p =>
                    _context.Likes.Count(l => l.PostId == p.Id) * 2 +
                    _context.Comments.Count(c => c.PostId == p.Id)
                ),
                _ => query.OrderByDescending(p => p.CreateTime)
            };

            var posts = await query.ToListAsync();

            var result = new List<PostResponseDto>();
            foreach (var post in posts)
            {
                result.Add(await MapToResponseDto(post, currentUser));
            }

            return result;
        }

        // ===== ПОЛУЧИТЬ ПОСТ ПО ID =====
        public async Task<PostResponseDto?> GetPostByIdAsync(int id, string currentUser)
        {
            var post = await _context.Posts.FindAsync(id);
            if (post == null) return null;

            return await MapToResponseDto(post, currentUser);
        }

        // ===== ОБНОВИТЬ ПОСТ =====
        public async Task<PostResponseDto?> UpdatePostAsync(int id, string username, UpdatePostDto dto)
        {
            var post = await _context.Posts.FindAsync(id);
            if (post == null) return null;

            // Проверка, что пост принадлежит пользователю
            if (post.Username != username)
                throw new UnauthorizedAccessException("Вы можете редактировать только свои посты");

            post.Content = dto.Content;
            post.Image = dto.Image ?? post.Image;
            post.Video = dto.Video ?? post.Video;
            post.EditTime = DateTime.UtcNow;

            // Валидация
            var validationResult = await _validator.ValidateAsync(post);
            if (!validationResult.IsValid)
            {
                throw new ValidationException(validationResult.Errors);
            }

            await _context.SaveChangesAsync();

            return await MapToResponseDto(post, username);
        }

        // ===== УДАЛИТЬ ПОСТ =====
        public async Task<bool> DeletePostAsync(int id, string username)
        {
            var post = await _context.Posts.FindAsync(id);
            if (post == null) return false;

            if (post.Username != username)
                throw new UnauthorizedAccessException("Вы можете удалять только свои посты");

            _context.Posts.Remove(post);
            await _context.SaveChangesAsync();

            return true;
        }

        // ===== ЛАЙКНУТЬ / УБРАТЬ ЛАЙК =====
        public async Task<bool> ToggleLikeAsync(int postId, string username)
        {
            var existing = await _context.Likes
                .FirstOrDefaultAsync(l => l.PostId == postId && l.Username == username);

            if (existing != null)
            {
                _context.Likes.Remove(existing);
                await _context.SaveChangesAsync();
                return false; // лайк убран
            }
            else
            {
                var like = new Like
                {
                    PostId = postId,
                    Username = username
                };
                await _context.Likes.AddAsync(like);
                await _context.SaveChangesAsync();
                return true; // лайк поставлен
            }
        }

        // ===== РЕАКЦИИ =====
        public async Task<Dictionary<string, int>> ToggleReactionAsync(int postId, string username, string emoji)
        {
            var existing = await _context.Reactions
                .FirstOrDefaultAsync(r => r.PostId == postId && r.Username == username);

            if (existing != null)
            {
                if (existing.Emoji == emoji)
                {
                    // Убираем реакцию
                    _context.Reactions.Remove(existing);
                }
                else
                {
                    // Меняем реакцию
                    existing.Emoji = emoji;
                }
            }
            else
            {
                // Добавляем новую реакцию
                var reaction = new Reaction
                {
                    PostId = postId,
                    Username = username,
                    Emoji = emoji
                };
                await _context.Reactions.AddAsync(reaction);
            }

            await _context.SaveChangesAsync();

            // Получаем все реакции для поста
            var reactions = await _context.Reactions
                .Where(r => r.PostId == postId)
                .GroupBy(r => r.Emoji)
                .Select(g => new { Emoji = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Emoji, x => x.Count);

            return reactions;
        }

        // ===== КОММЕНТАРИИ =====
        public async Task<CommentDto> AddCommentAsync(int postId, string username, string content)
        {
            var comment = new Comment
            {
                PostId = postId,
                Username = username,
                Content = content
            };

            await _context.Comments.AddAsync(comment);
            await _context.SaveChangesAsync();

            return new CommentDto
            {
                Id = comment.Id,
                Username = comment.Username,
                Content = comment.Content,
                CreateTime = comment.CreateTime,
                IsEdited = comment.IsEdited
            };
        }

        public async Task<bool> DeleteCommentAsync(int commentId, string username)
        {
            var comment = await _context.Comments.FindAsync(commentId);
            if (comment == null) return false;

            if (comment.Username != username)
                throw new UnauthorizedAccessException("Вы можете удалять только свои комментарии");

            _context.Comments.Remove(comment);
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<CommentDto?> EditCommentAsync(int commentId, string username, string content)
        {
            var comment = await _context.Comments.FindAsync(commentId);
            if (comment == null) return null;

            if (comment.Username != username)
                throw new UnauthorizedAccessException("Вы можете редактировать только свои комментарии");

            comment.Content = content;
            comment.IsEdited = true;
            comment.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return new CommentDto
            {
                Id = comment.Id,
                Username = comment.Username,
                Content = comment.Content,
                CreateTime = comment.CreateTime,
                IsEdited = comment.IsEdited
            };
        }

        // ===== МАППИНГ =====
        private async Task<PostResponseDto> MapToResponseDto(Post post, string? currentUser = null)
        {
            var likeCount = await _context.Likes.CountAsync(l => l.PostId == post.Id);
            var commentCount = await _context.Comments.CountAsync(c => c.PostId == post.Id);

            var reactions = await _context.Reactions
                .Where(r => r.PostId == post.Id)
                .GroupBy(r => r.Emoji)
                .Select(g => new { Emoji = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Emoji, x => x.Count);

            var userReaction = string.Empty;
            if (currentUser != null)
            {
                var ur = await _context.Reactions
                    .FirstOrDefaultAsync(r => r.PostId == post.Id && r.Username == currentUser);
                userReaction = ur?.Emoji ?? string.Empty;
            }

            var userLiked = false;
            if (currentUser != null)
            {
                userLiked = await _context.Likes
                    .AnyAsync(l => l.PostId == post.Id && l.Username == currentUser);
            }

            var comments = await _context.Comments
                .Where(c => c.PostId == post.Id)
                .OrderBy(c => c.CreateTime)
                .Select(c => new CommentDto
                {
                    Id = c.Id,
                    Username = c.Username,
                    Content = c.Content,
                    CreateTime = c.CreateTime,
                    IsEdited = c.IsEdited
                })
                .ToListAsync();

            return new PostResponseDto
            {
                Id = post.Id,
                Username = post.Username,
                Content = post.Content,
                Image = post.Image,
                Video = post.Video,
                CreateTime = post.CreateTime,
                EditTime = post.EditTime,
                LikeCount = likeCount,
                CommentCount = commentCount,
                UserLiked = userLiked,
                Reactions = reactions,
                UserReaction = userReaction,
                Comments = comments
            };
        }
    }
}