using CheburChat.Donain;
using CheburChat.Application.Interfaces;
using CheburChat.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace CheburChat.Application.Services
{
    public class MessageService
    {
        private readonly IChChatDbContext _context;
        private readonly FriendService _friendService;

        public MessageService(IChChatDbContext context, FriendService friendService)
        {
            _context = context;
            _friendService = friendService;
        }

        // ===== ОТПРАВИТЬ СООБЩЕНИЕ =====
        public async Task<MessageResponseDto> SendMessageAsync(string sender, string receiver, string content, int? replyTo = null)
        {
            if (sender == receiver)
                throw new InvalidOperationException("Нельзя отправить сообщение самому себе");

            var receiverExists = await _context.Users.AnyAsync(u => u.UserName == receiver);
            if (!receiverExists)
                throw new InvalidOperationException($"Пользователь '{receiver}' не найден");

            // ВРЕМЕННО ОТКЛЮЧАЕМ ПРОВЕРКУ НА ДРУЗЕЙ
            // var areFriends = await _friendService.AreFriendsAsync(sender, receiver);
            // if (!areFriends)
            //     throw new InvalidOperationException($"Вы не друзья с {receiver}");

            var message = new Message
            {
                Sender = sender,
                Receiver = receiver,
                Content = content,
                Type = MessageTypeEnum.Text,
                ReplyTo = replyTo,
                CreateTime = DateTime.UtcNow
            };

            await _context.Messages.AddAsync(message);
            await _context.SaveChangesAsync();

            return await MapToResponseDto(message);
        }

        // ===== ОТПРАВИТЬ ГОЛОСОВОЕ СООБЩЕНИЕ =====
        public async Task<MessageResponseDto> SendVoiceMessageAsync(string sender, string receiver, string audioUrl, int duration)
        {
            if (sender == receiver)
                throw new InvalidOperationException("Нельзя отправить сообщение самому себе");

            var receiverExists = await _context.Users.AnyAsync(u => u.UserName == receiver);
            if (!receiverExists)
                throw new InvalidOperationException($"Пользователь '{receiver}' не найден");

            var message = new Message
            {
                Sender = sender,
                Receiver = receiver,
                Content = audioUrl, // ← Ссылка на аудиофайл
                Type = MessageTypeEnum.Voice,
                Duration = duration,
                CreateTime = DateTime.UtcNow
            };

            await _context.Messages.AddAsync(message);
            await _context.SaveChangesAsync();

            return await MapToResponseDto(message);
        }

        // ===== ПОЛУЧИТЬ СООБЩЕНИЯ С ДРУГОМ =====
        public async Task<List<MessageResponseDto>> GetMessagesWithFriendAsync(string currentUser, string friend)
        {
            var unreadMessages = await _context.Messages
                .Where(m => m.Sender == friend && m.Receiver == currentUser && !m.IsRead)
                .ToListAsync();

            foreach (var msg in unreadMessages)
            {
                msg.IsRead = true;
            }
            await _context.SaveChangesAsync();

            var messages = await _context.Messages
                .Where(m =>
                    (m.Sender == currentUser && m.Receiver == friend) ||
                    (m.Sender == friend && m.Receiver == currentUser))
                .OrderBy(m => m.CreateTime)
                .ToListAsync();

            var result = new List<MessageResponseDto>();
            foreach (var msg in messages)
            {
                result.Add(await MapToResponseDto(msg));
            }

            return result;
        }

        // ===== ПОЛУЧИТЬ ДИАЛОГИ =====
        public async Task<List<ConversationDto>> GetConversationsAsync(string username)
        {
            var conversations = await _context.Messages
                .Where(m => m.Sender == username || m.Receiver == username)
                .GroupBy(m => m.Sender == username ? m.Receiver : m.Sender)
                .Select(g => new
                {
                    Friend = g.Key,
                    LastMessage = g.OrderByDescending(m => m.CreateTime).FirstOrDefault(),
                    UnreadCount = g.Count(m => m.Receiver == username && !m.IsRead)
                })
                .ToListAsync();

            var result = new List<ConversationDto>();
            foreach (var conv in conversations)
            {
                result.Add(new ConversationDto
                {
                    Friend = conv.Friend,
                    LastMessage = conv.LastMessage?.Content ?? string.Empty,
                    LastMessageTime = conv.LastMessage?.CreateTime,
                    UnreadCount = conv.UnreadCount
                });
            }

            return result;
        }

        // ===== УДАЛИТЬ СООБЩЕНИЕ =====
        public async Task<bool> DeleteMessageAsync(int messageId, string username)
        {
            var message = await _context.Messages.FindAsync(messageId);
            if (message == null) return false;

            if (message.Sender != username)
                throw new UnauthorizedAccessException("Вы можете удалять только свои сообщения");

            _context.Messages.Remove(message);
            await _context.SaveChangesAsync();

            return true;
        }

        // ===== РЕДАКТИРОВАТЬ СООБЩЕНИЕ =====
        public async Task<MessageResponseDto?> EditMessageAsync(int messageId, string username, string content)
        {
            var message = await _context.Messages.FindAsync(messageId);
            if (message == null) return null;

            if (message.Sender != username)
                throw new UnauthorizedAccessException("Вы можете редактировать только свои сообщения");

            message.Content = content;
            message.IsEdited = true;
            message.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return await MapToResponseDto(message);
        }

        // ===== МАППИНГ =====
        private async Task<MessageResponseDto> MapToResponseDto(Message message)
        {
            var avatar = await _context.Users
                .Where(u => u.UserName == message.Sender)
                .Select(u => u.Avatar)
                .FirstOrDefaultAsync();

            return new MessageResponseDto
            {
                Id = message.Id,
                Sender = message.Sender,
                Receiver = message.Receiver,
                Content = message.Content,
                Avatar = avatar,
                CreateTime = message.CreateTime,
                IsRead = message.IsRead,
                IsDelivered = message.IsDelivered,
                IsEdited = message.IsEdited,
                Type = message.Type.ToString().ToLower(),
                Duration = message.Duration // ← Добавлено
            };
        }
    }
}