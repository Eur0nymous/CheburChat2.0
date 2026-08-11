using CheburChat.Donain;
using CheburChat.Application.Interfaces;
using CheburChat.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace CheburChat.Application.Services
{
    public class FriendService
    {
        private readonly IChChatDbContext _context;
        private Dictionary<string, string> _userConnections; // Убрали readonly

        public FriendService(IChChatDbContext context)
        {
            _context = context;
            _userConnections = new Dictionary<string, string>(); // Инициализируем пустым
        }

        // ===== УСТАНОВИТЬ ПОДКЛЮЧЕНИЯ (вызывается из ChatHub) =====
        public void SetUserConnections(Dictionary<string, string> connections)
        {
            _userConnections = connections ?? new Dictionary<string, string>();
        }

        // ===== ОТПРАВИТЬ ЗАЯВКУ =====
        public async Task<bool> SendFriendRequestAsync(string fromUser, string toUser)
        {
            if (fromUser == toUser)
                throw new InvalidOperationException("Нельзя добавить себя в друзья");

            var receiverExists = await _context.Users.AnyAsync(u => u.UserName == toUser);
            if (!receiverExists)
                throw new InvalidOperationException($"Пользователь '{toUser}' не найден");

            var existing = await _context.Friends
                .FirstOrDefaultAsync(f =>
                    (f.User1 == fromUser && f.User2 == toUser) ||
                    (f.User1 == toUser && f.User2 == fromUser));

            if (existing != null)
            {
                if (existing.Status == FriendStatus.Accepted)
                    throw new InvalidOperationException("Вы уже друзья");
                if (existing.Status == FriendStatus.Pending)
                    throw new InvalidOperationException("Заявка уже отправлена");
            }

            var friend = new Friend
            {
                User1 = fromUser,
                User2 = toUser,
                Status = FriendStatus.Pending
            };

            await _context.Friends.AddAsync(friend);
            await _context.SaveChangesAsync();

            return true;
        }

        // ===== ПРИНЯТЬ ЗАЯВКУ =====
        public async Task<bool> AcceptFriendRequestAsync(string currentUser, string fromUser)
        {
            var request = await _context.Friends
                .FirstOrDefaultAsync(f =>
                    f.User1 == fromUser && f.User2 == currentUser && f.Status == FriendStatus.Pending);

            if (request == null)
                throw new InvalidOperationException("Заявка не найдена или уже обработана");

            request.Status = FriendStatus.Accepted;
            await _context.SaveChangesAsync();

            return true;
        }

        // ===== ОТКЛОНИТЬ ЗАЯВКУ =====
        public async Task<bool> DeclineFriendRequestAsync(string currentUser, string fromUser)
        {
            var request = await _context.Friends
                .FirstOrDefaultAsync(f =>
                    f.User1 == fromUser && f.User2 == currentUser && f.Status == FriendStatus.Pending);

            if (request == null)
                throw new InvalidOperationException("Заявка не найдена");

            _context.Friends.Remove(request);
            await _context.SaveChangesAsync();

            return true;
        }

        // ===== УДАЛИТЬ ИЗ ДРУЗЕЙ =====
        public async Task<bool> RemoveFriendAsync(string currentUser, string friendUsername)
        {
            if (currentUser == friendUsername)
                throw new InvalidOperationException("Нельзя удалить себя из друзей");

            var friend = await _context.Friends
                .FirstOrDefaultAsync(f =>
                    (f.User1 == currentUser && f.User2 == friendUsername) ||
                    (f.User1 == friendUsername && f.User2 == currentUser) &&
                    f.Status == FriendStatus.Accepted);

            if (friend == null)
                throw new InvalidOperationException("Пользователь не в друзьях");

            _context.Friends.Remove(friend);
            await _context.SaveChangesAsync();

            return true;
        }

        // ===== ПОЛУЧИТЬ ВХОДЯЩИЕ ЗАЯВКИ =====
        public async Task<List<FriendRequestDto>> GetIncomingRequestsAsync(string username)
        {
            var requests = await _context.Friends
                .Where(f => f.User2 == username && f.Status == FriendStatus.Pending)
                .Select(f => new FriendRequestDto
                {
                    Username = f.User1
                })
                .ToListAsync();

            return requests;
        }

        // ===== ПОЛУЧИТЬ ДРУЗЕЙ =====
        public async Task<List<FriendResponseDto>> GetFriendsAsync(string username)
        {
            var friends = await _context.Friends
                .Where(f =>
                    (f.User1 == username || f.User2 == username) &&
                    f.Status == FriendStatus.Accepted)
                .Select(f => new FriendResponseDto
                {
                    Username = f.User1 == username ? f.User2 : f.User1,
                    Status = "accepted"
                })
                .ToListAsync();

            var result = new List<FriendResponseDto>();
            foreach (var friend in friends)
            {
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.UserName == friend.Username);

                result.Add(new FriendResponseDto
                {
                    Username = friend.Username,
                    Avatar = user?.Avatar,
                    Bio = user?.Bio,
                    IsOnline = IsUserOnline(friend.Username)
                });
            }

            return result;
        }

        // ===== ПОЛУЧИТЬ ДРУЗЕЙ С ОНЛАЙН-СТАТУСОМ =====
        public async Task<List<FriendResponseDto>> GetFriendsWithStatusAsync(string username)
        {
            return await GetFriendsAsync(username);
        }

        // ===== ПРОВЕРИТЬ, ДРУЗЬЯ ЛИ =====
        public async Task<bool> AreFriendsAsync(string user1, string user2)
        {
            if (user1 == user2) return false;

            return await _context.Friends
                .AnyAsync(f =>
                    ((f.User1 == user1 && f.User2 == user2) ||
                     (f.User1 == user2 && f.User2 == user1)) &&
                    f.Status == FriendStatus.Accepted);
        }

        // ===== ПРОВЕРИТЬ, ЕСТЬ ЛИ ЗАЯВКА =====
        public async Task<bool> HasPendingRequestAsync(string fromUser, string toUser)
        {
            return await _context.Friends
                .AnyAsync(f =>
                    f.User1 == fromUser && f.User2 == toUser &&
                    f.Status == FriendStatus.Pending);
        }

        // ===== ОНЛАЙН-СТАТУС =====
        private bool IsUserOnline(string username)
        {
            if (_userConnections == null) return false;
            return _userConnections.ContainsKey(username);
        }

        // ===== ПОЛУЧИТЬ КОЛИЧЕСТВО ДРУЗЕЙ =====
        public async Task<int> GetFriendsCountAsync(string username)
        {
            return await _context.Friends
                .CountAsync(f =>
                    (f.User1 == username || f.User2 == username) &&
                    f.Status == FriendStatus.Accepted);
        }

        // ===== ПОЛУЧИТЬ ОНЛАЙН-ДРУЗЕЙ =====
        public async Task<List<string>> GetOnlineFriendsAsync(string username)
        {
            var friends = await GetFriendsAsync(username);
            return friends.Where(f => f.IsOnline).Select(f => f.Username).ToList();
        }

        // ===== ПОЛУЧИТЬ ПОЛЬЗОВАТЕЛЯ ПО ИМЕНИ =====
        public async Task<User?> GetUserByUsernameAsync(string username)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.UserName == username);
        }
    }
}