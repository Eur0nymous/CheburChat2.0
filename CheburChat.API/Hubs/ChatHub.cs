using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using CheburChat.Application.Services;
using CheburChat.Application.DTOs;
using CheburChat.Application.DTOs.Post;
using System.Security.Claims;

namespace CheburChat.API.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly PostService _postService;
        private readonly MessageService _messageService;
        private readonly FriendService _friendService;
        private static readonly Dictionary<string, string> _userConnections = new();

        public ChatHub(PostService postService, MessageService messageService, FriendService friendService)
        {
            _postService = postService;
            _messageService = messageService;
            _friendService = friendService;
            _friendService.SetUserConnections(_userConnections);
        }

        public override async Task OnConnectedAsync()
        {
            var username = GetUsername();
            if (!string.IsNullOrEmpty(username))
            {
                _userConnections[username] = Context.ConnectionId;
                await Clients.All.SendAsync("UserOnline", username);
                await Clients.Caller.SendAsync("OnlineUsers", _userConnections.Keys.ToList());
                Console.WriteLine($"✅ {username} подключился через JWT");
            }
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var username = GetUsername();
            if (!string.IsNullOrEmpty(username))
            {
                _userConnections.Remove(username);
                await Clients.All.SendAsync("UserOffline", username);
                Console.WriteLine($"❌ {username} отключился");
            }
            await base.OnDisconnectedAsync(exception);
        }

        private string? GetUsername()
        {
            return Context.User?.Identity?.Name;
        }

        // ===== ОТПРАВКА СООБЩЕНИЯ С ПОДРОБНЫМИ ЛОГАМИ =====
        public async Task SendMessage(string receiver, string content, int? replyTo = null)
        {
            var sender = GetUsername();
            Console.WriteLine($"📨 [START] SendMessage: sender='{sender}', receiver='{receiver}', content='{content}'");

            if (string.IsNullOrEmpty(sender))
            {
                Console.WriteLine("❌ [ERROR] sender is null or empty");
                await Clients.Caller.SendAsync("Error", "Не удалось определить отправителя");
                return;
            }

            try
            {
                Console.WriteLine("📨 [1] Вызов MessageService.SendMessageAsync...");
                var message = await _messageService.SendMessageAsync(sender, receiver, content, replyTo);
                Console.WriteLine($"✅ [2] Сообщение сохранено, ID: {message.Id}");

                Console.WriteLine("📨 [3] Отправляем MessageSent отправителю...");
                await Clients.Caller.SendAsync("MessageSent", message);
                Console.WriteLine("✅ [4] MessageSent отправлен");

                if (_userConnections.TryGetValue(receiver, out var receiverConnectionId))
                {
                    Console.WriteLine($"📨 [5] Отправляем NewMessage получателю {receiver}...");
                    await Clients.Client(receiverConnectionId).SendAsync("NewMessage", message);
                    Console.WriteLine($"✅ [6] Сообщение доставлено {receiver}");
                }
                else
                {
                    Console.WriteLine($"⚠️ [6] {receiver} не в сети, сообщение сохранено");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ [ERROR] Исключение: {ex.Message}");
                Console.WriteLine($"❌ [ERROR] StackTrace: {ex.StackTrace}");
                await Clients.Caller.SendAsync("Error", ex.Message);
            }
        }

        // ===== ОСТАЛЬНЫЕ МЕТОДЫ (друзья, посты) =====
        public async Task SendFriendRequest(string toUser)
        {
            var fromUser = GetUsername();
            if (string.IsNullOrEmpty(fromUser))
            {
                await Clients.Caller.SendAsync("Error", "Не удалось определить отправителя");
                return;
            }

            try
            {
                await _friendService.SendFriendRequestAsync(fromUser, toUser);

                if (_userConnections.TryGetValue(toUser, out var receiverConnectionId))
                {
                    await Clients.Client(receiverConnectionId).SendAsync("NewFriendRequest", new
                    {
                        FromUser = fromUser,
                        Message = $"{fromUser} хочет добавить вас в друзья"
                    });
                }

                await Clients.Caller.SendAsync("FriendRequestSent", new
                {
                    ToUser = toUser,
                    Message = $"Заявка отправлена {toUser}"
                });

                Console.WriteLine($"📨 Заявка от {fromUser} к {toUser}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка: {ex.Message}");
                await Clients.Caller.SendAsync("Error", ex.Message);
            }
        }

        public async Task AcceptFriendRequest(string fromUser)
        {
            var currentUser = GetUsername();
            if (string.IsNullOrEmpty(currentUser))
            {
                await Clients.Caller.SendAsync("Error", "Не удалось определить пользователя");
                return;
            }

            try
            {
                await _friendService.AcceptFriendRequestAsync(currentUser, fromUser);

                await Clients.Caller.SendAsync("FriendRequestAccepted", new
                {
                    FromUser = fromUser,
                    Message = $"Вы приняли заявку от {fromUser}"
                });

                if (_userConnections.TryGetValue(fromUser, out var senderConnectionId))
                {
                    await Clients.Client(senderConnectionId).SendAsync("FriendRequestAccepted", new
                    {
                        FromUser = currentUser,
                        Message = $"{currentUser} принял вашу заявку"
                    });
                }

                Console.WriteLine($"✅ Заявка от {fromUser} принята пользователем {currentUser}");
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("Error", ex.Message);
            }
        }

        public async Task DeclineFriendRequest(string fromUser)
        {
            var currentUser = GetUsername();
            if (string.IsNullOrEmpty(currentUser))
            {
                await Clients.Caller.SendAsync("Error", "Не удалось определить пользователя");
                return;
            }

            try
            {
                await _friendService.DeclineFriendRequestAsync(currentUser, fromUser);
                await Clients.Caller.SendAsync("FriendRequestDeclined", new
                {
                    FromUser = fromUser,
                    Message = $"Заявка от {fromUser} отклонена"
                });

                Console.WriteLine($"❌ Заявка от {fromUser} отклонена пользователем {currentUser}");
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("Error", ex.Message);
            }
        }

        public async Task RemoveFriend(string friendUsername)
        {
            var currentUser = GetUsername();
            if (string.IsNullOrEmpty(currentUser))
            {
                await Clients.Caller.SendAsync("Error", "Не удалось определить пользователя");
                return;
            }

            try
            {
                await _friendService.RemoveFriendAsync(currentUser, friendUsername);

                await Clients.Caller.SendAsync("FriendRemoved", new
                {
                    Friend = friendUsername,
                    Message = $"Вы удалили {friendUsername} из друзей"
                });

                Console.WriteLine($"🗑️ {currentUser} удалил из друзей {friendUsername}");
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("Error", ex.Message);
            }
        }

        public async Task GetOnlineUsers()
        {
            var username = GetUsername();
            if (string.IsNullOrEmpty(username)) return;

            var onlineUsers = _userConnections.Keys.ToList();
            await Clients.Caller.SendAsync("OnlineUsers", onlineUsers);
        }

        // ===== ПОСТЫ =====
        public async Task SendNewPost(CreatePostDto dto)
        {
            var username = GetUsername();
            if (string.IsNullOrEmpty(username)) return;

            try
            {
                var post = await _postService.CreatePostAsync(username, dto);
                await Clients.All.SendAsync("NewPost", post);
                Console.WriteLine($"📝 Новый пост от {username}");
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("Error", ex.Message);
            }
        }

        public async Task LikePost(int postId)
        {
            var username = GetUsername();
            if (string.IsNullOrEmpty(username)) return;

            try
            {
                var liked = await _postService.ToggleLikeAsync(postId, username);
                var post = await _postService.GetPostByIdAsync(postId, username);

                await Clients.All.SendAsync("PostLiked", new
                {
                    PostId = postId,
                    Username = username,
                    Liked = liked,
                    LikeCount = post?.LikeCount ?? 0
                });
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("Error", ex.Message);
            }
        }

        public async Task ReactToPost(int postId, string emoji)
        {
            var username = GetUsername();
            if (string.IsNullOrEmpty(username)) return;

            try
            {
                var reactions = await _postService.ToggleReactionAsync(postId, username, emoji);
                await Clients.All.SendAsync("PostReacted", new
                {
                    PostId = postId,
                    Username = username,
                    Reactions = reactions,
                    UserReaction = emoji
                });
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("Error", ex.Message);
            }
        }

        public async Task SendComment(int postId, string content)
        {
            var username = GetUsername();
            if (string.IsNullOrEmpty(username)) return;

            try
            {
                var comment = await _postService.AddCommentAsync(postId, username, content);
                await Clients.All.SendAsync("NewComment", new
                {
                    PostId = postId,
                    Comment = comment
                });
                Console.WriteLine($"💬 Комментарий от {username} к посту {postId}");
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("Error", ex.Message);
            }
        }

        public async Task SendTyping(string receiver, bool isTyping)
        {
            var sender = GetUsername();
            if (string.IsNullOrEmpty(sender)) return;

            if (_userConnections.TryGetValue(receiver, out var receiverConnectionId))
            {
                await Clients.Client(receiverConnectionId).SendAsync("UserTyping", new
                {
                    Username = sender,
                    IsTyping = isTyping
                });
            }
        }

        public async Task MarkMessagesAsRead(string friend)
        {
            var username = GetUsername();
            if (string.IsNullOrEmpty(username)) return;

            try
            {
                await _messageService.GetMessagesWithFriendAsync(username, friend);

                if (_userConnections.TryGetValue(friend, out var friendConnectionId))
                {
                    await Clients.Client(friendConnectionId).SendAsync("MessagesRead", new
                    {
                        Friend = username
                    });
                }
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("Error", ex.Message);
            }
        }
    }
}