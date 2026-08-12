using CheburChat.Donain;
using CheburChat.Application.Interfaces;
using CheburChat.Application.DTOs.Group;
using Microsoft.EntityFrameworkCore;

namespace CheburChat.Application.Services
{
    public class GroupService
    {
        private readonly IChChatDbContext _context;
        private readonly FileService _fileService;

        public GroupService(IChChatDbContext context, FileService fileService)
        {
            _context = context;
            _fileService = fileService;
        }

        // ===== ПРОВЕРКА, ЯВЛЯЕТСЯ ЛИ ПОЛЬЗОВАТЕЛЬ УЧАСТНИКОМ =====
        public async Task<bool> IsMemberAsync(int groupId, string username)
        {
            return await _context.GroupMembers.AnyAsync(m => m.GroupId == groupId && m.Username == username);
        }

        // ===== СОЗДАНИЕ ГРУППЫ =====
        public async Task<GroupResponseDto> CreateGroupAsync(string creator, CreateGroupDto dto)
        {
            // Проверяем, что участники существуют
            var allMembers = new List<string> { creator };
            allMembers.AddRange(dto.Members.Where(m => m != creator));

            foreach (var member in allMembers)
            {
                var exists = await _context.Users.AnyAsync(u => u.UserName == member);
                if (!exists)
                    throw new InvalidOperationException($"Пользователь '{member}' не найден");
            }

            string? avatarPath = null;
            if (!string.IsNullOrEmpty(dto.AvatarBase64))
            {
                try
                {
                    var bytes = Convert.FromBase64String(dto.AvatarBase64);
                    avatarPath = await _fileService.SaveBase64FileAsync(bytes, "avatar.jpg", "avatars");
                }
                catch (FormatException)
                {
                    throw new InvalidOperationException("Неверный формат Base64 для аватарки");
                }
            }

            var group = new GroupChat
            {
                Name = dto.Name,
                Avatar = avatarPath,
                CreatedBy = creator,
                CreateTime = DateTime.UtcNow
            };

            await _context.GroupChats.AddAsync(group);
            await _context.SaveChangesAsync();

            // Добавляем участников
            foreach (var member in allMembers)
            {
                await _context.GroupMembers.AddAsync(new GroupMember
                {
                    GroupId = group.Id,
                    Username = member,
                    JoinedAt = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();

            return await MapToResponseDto(group);
        }

        // ===== ПОЛУЧИТЬ ВСЕ ГРУППЫ ПОЛЬЗОВАТЕЛЯ =====
        public async Task<List<GroupResponseDto>> GetUserGroupsAsync(string username)
        {
            var groups = await _context.GroupChats
                .Where(g => _context.GroupMembers.Any(m => m.GroupId == g.Id && m.Username == username))
                .OrderByDescending(g => g.CreateTime)
                .ToListAsync();

            var result = new List<GroupResponseDto>();
            foreach (var group in groups)
            {
                result.Add(await MapToResponseDto(group));
            }

            return result;
        }

        // ===== ПОЛУЧИТЬ ГРУППУ ПО ID =====
        public async Task<GroupResponseDto?> GetGroupByIdAsync(int groupId, string username)
        {
            var isMember = await _context.GroupMembers.AnyAsync(m => m.GroupId == groupId && m.Username == username);
            if (!isMember)
                throw new UnauthorizedAccessException("Вы не участник этой группы");

            var group = await _context.GroupChats.FindAsync(groupId);
            if (group == null)
                return null;

            return await MapToResponseDto(group);
        }

        // ===== ПОЛУЧИТЬ УЧАСТНИКОВ ГРУППЫ =====
        public async Task<List<GroupMemberDto>> GetGroupMembersAsync(int groupId)
        {
            var members = await _context.GroupMembers
                .Where(m => m.GroupId == groupId)
                .Select(m => new GroupMemberDto
                {
                    Username = m.Username,
                    Avatar = _context.Users.FirstOrDefault(u => u.UserName == m.Username)!.Avatar,
                    JoinedAt = m.JoinedAt
                })
                .ToListAsync();

            return members;
        }

        // ===== ДОБАВИТЬ УЧАСТНИКА =====
        public async Task AddMemberAsync(int groupId, string username, string adder)
        {
            var isMember = await _context.GroupMembers.AnyAsync(m => m.GroupId == groupId && m.Username == adder);
            if (!isMember)
                throw new UnauthorizedAccessException("Вы не участник этой группы");

            var exists = await _context.Users.AnyAsync(u => u.UserName == username);
            if (!exists)
                throw new InvalidOperationException($"Пользователь '{username}' не найден");

            var alreadyMember = await _context.GroupMembers.AnyAsync(m => m.GroupId == groupId && m.Username == username);
            if (alreadyMember)
                throw new InvalidOperationException($"Пользователь '{username}' уже в группе");

            await _context.GroupMembers.AddAsync(new GroupMember
            {
                GroupId = groupId,
                Username = username,
                JoinedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
        }

        // ===== ВЫЙТИ ИЗ ГРУППЫ =====
        public async Task LeaveGroupAsync(int groupId, string username)
        {
            var member = await _context.GroupMembers
                .FirstOrDefaultAsync(m => m.GroupId == groupId && m.Username == username);

            if (member == null)
                throw new InvalidOperationException("Вы не участник этой группы");

            // Если создатель выходит — удаляем группу
            var group = await _context.GroupChats.FindAsync(groupId);
            if (group != null && group.CreatedBy == username)
            {
                _context.GroupChats.Remove(group);
            }
            else
            {
                _context.GroupMembers.Remove(member);
            }

            await _context.SaveChangesAsync();
        }

        // ===== ОТПРАВИТЬ СООБЩЕНИЕ В ГРУППУ =====
        public async Task<GroupMessageDto> SendGroupMessageAsync(int groupId, string sender, string content, int? replyTo = null)
        {
            var isMember = await _context.GroupMembers.AnyAsync(m => m.GroupId == groupId && m.Username == sender);
            if (!isMember)
                throw new UnauthorizedAccessException("Вы не участник этой группы");

            var message = new GroupMessage
            {
                GroupId = groupId,
                Sender = sender,
                Content = content,
                Type = MessageTypeEnum.Text,
                ReplyTo = replyTo,
                CreateTime = DateTime.UtcNow
            };

            await _context.GroupMessages.AddAsync(message);
            await _context.SaveChangesAsync();

            return await MapToGroupMessageDto(message);
        }

        // ===== ПОЛУЧИТЬ СООБЩЕНИЯ ГРУППЫ =====
        public async Task<List<GroupMessageDto>> GetGroupMessagesAsync(int groupId, string username)
        {
            var isMember = await _context.GroupMembers.AnyAsync(m => m.GroupId == groupId && m.Username == username);
            if (!isMember)
                throw new UnauthorizedAccessException("Вы не участник этой группы");

            var messages = await _context.GroupMessages
                .Where(m => m.GroupId == groupId)
                .OrderBy(m => m.CreateTime)
                .ToListAsync();

            var result = new List<GroupMessageDto>();
            foreach (var msg in messages)
            {
                result.Add(await MapToGroupMessageDto(msg));
            }

            return result;
        }

        // ===== МАППИНГ =====
        private async Task<GroupResponseDto> MapToResponseDto(GroupChat group)
        {
            var memberCount = await _context.GroupMembers.CountAsync(m => m.GroupId == group.Id);
            var lastMessage = await _context.GroupMessages
                .Where(m => m.GroupId == group.Id)
                .OrderByDescending(m => m.CreateTime)
                .FirstOrDefaultAsync();

            return new GroupResponseDto
            {
                Id = group.Id,
                Name = group.Name,
                Avatar = group.Avatar,
                CreatedBy = group.CreatedBy,
                CreateTime = group.CreateTime,
                MemberCount = memberCount,
                LastMessage = lastMessage?.Content,
                LastMessageTime = lastMessage?.CreateTime
            };
        }

        private async Task<GroupMessageDto> MapToGroupMessageDto(GroupMessage message)
        {
            var avatar = await _context.Users
                .Where(u => u.UserName == message.Sender)
                .Select(u => u.Avatar)
                .FirstOrDefaultAsync();

            return new GroupMessageDto
            {
                Id = message.Id,
                Sender = message.Sender,
                Content = message.Content,
                Avatar = avatar,
                CreateTime = message.CreateTime,
                IsEdited = message.IsEdited,
                Type = message.Type.ToString().ToLower()
            };
        }
    }
}