using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using CheburChat.Application.Services;
using CheburChat.Application.DTOs;
using CheburChat.Application.DTOs.Post;
using CheburChat.Donain;
using System.Security.Claims;

namespace CheburChat.API.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly PostService _postService;
        private readonly MessageService _messageService;
        private readonly FriendService _friendService;
        private readonly GroupService _groupService;
        private readonly CallService _callService;

        private static readonly Dictionary<string, string> _userConnections = new();

        public ChatHub(
            PostService postService,
            MessageService messageService,
            FriendService friendService,
            GroupService groupService,
            CallService callService)
        {
            _postService = postService;
            _messageService = messageService;
            _friendService = friendService;
            _groupService = groupService;
            _callService = callService;
            _friendService.SetUserConnections(_userConnections);
        }

        // ============================================================
        // ===== ПОДКЛЮЧЕНИЕ / ОТКЛЮЧЕНИЕ =====
        // ============================================================

        public override async Task OnConnectedAsync()
        {
            try
            {
                var username = GetUsername();
                if (!string.IsNullOrEmpty(username))
                {
                    Console.WriteLine($"🔗 Попытка подключения: {username}");

                    _userConnections[username] = Context.ConnectionId;
                    await Clients.All.SendAsync("UserOnline", username);
                    await Clients.Caller.SendAsync("OnlineUsers", _userConnections.Keys.ToList());

                    Console.WriteLine($"✅ {username} подключился через JWT");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ ОШИБКА В OnConnectedAsync: {ex.Message}");
                Console.WriteLine($"❌ СТЕК: {ex.StackTrace}");
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            if (exception != null)
            {
                Console.WriteLine($"❌ Ошибка отключения: {exception.Message}");
            }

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

        // ============================================================
        // ===== ПОЛУЧИТЬ ОНЛАЙН ПОЛЬЗОВАТЕЛЕЙ =====
        // ============================================================

        public async Task GetOnlineUsers()
        {
            var username = GetUsername();
            if (string.IsNullOrEmpty(username)) return;

            var onlineUsers = _userConnections.Keys.ToList();
            await Clients.Caller.SendAsync("OnlineUsers", onlineUsers);
        }

        // ============================================================
        // ===== ДРУЗЬЯ =====
        // ============================================================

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

        // ============================================================
        // ===== ПОСТЫ =====
        // ============================================================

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

        // ============================================================
        // ===== ЛИЧНЫЕ СООБЩЕНИЯ =====
        // ============================================================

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

        // ============================================================
        // ===== ГРУППОВЫЕ ЧАТЫ =====
        // ============================================================

        public async Task JoinGroup(int groupId)
        {
            var username = GetUsername();
            if (string.IsNullOrEmpty(username))
            {
                await Clients.Caller.SendAsync("Error", "Не удалось определить пользователя");
                return;
            }

            try
            {
                var isMember = await _groupService.IsMemberAsync(groupId, username);
                if (!isMember)
                {
                    await Clients.Caller.SendAsync("Error", "Вы не участник этой группы");
                    return;
                }

                await Groups.AddToGroupAsync(Context.ConnectionId, $"group-{groupId}");
                Console.WriteLine($"🔗 {username} присоединился к группе {groupId}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка JoinGroup: {ex.Message}");
                await Clients.Caller.SendAsync("Error", ex.Message);
            }
        }

        public async Task LeaveGroup(int groupId)
        {
            var username = GetUsername();
            if (string.IsNullOrEmpty(username))
            {
                await Clients.Caller.SendAsync("Error", "Не удалось определить пользователя");
                return;
            }

            try
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"group-{groupId}");
                Console.WriteLine($"🔗 {username} покинул группу {groupId}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка LeaveGroup: {ex.Message}");
                await Clients.Caller.SendAsync("Error", ex.Message);
            }
        }

        public async Task SendGroupMessage(int groupId, string content, int? replyTo = null)
        {
            var sender = GetUsername();
            Console.WriteLine($"📨 SendGroupMessage вызван: groupId={groupId}, sender={sender}, content={content}");

            if (string.IsNullOrEmpty(sender))
            {
                await Clients.Caller.SendAsync("Error", "Не удалось определить отправителя");
                return;
            }

            try
            {
                var isMember = await _groupService.IsMemberAsync(groupId, sender);
                if (!isMember)
                {
                    await Clients.Caller.SendAsync("Error", "Вы не участник этой группы");
                    return;
                }

                var message = await _groupService.SendGroupMessageAsync(groupId, sender, content, replyTo);
                Console.WriteLine($"✅ Групповое сообщение сохранено, ID: {message.Id}");

                await Clients.Group($"group-{groupId}").SendAsync("NewGroupMessage", message);
                Console.WriteLine($"📨 Групповое сообщение отправлено в группу {groupId}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка в SendGroupMessage: {ex.Message}");
                Console.WriteLine($"❌ Стек: {ex.StackTrace}");
                await Clients.Caller.SendAsync("Error", ex.Message);
            }
        }

        // ============================================================
        // ===== ЗВОНКИ =====
        // ============================================================

        public async Task StartCall(string callee, CallType type)
        {
            var caller = GetUsername();
            if (string.IsNullOrEmpty(caller))
            {
                await Clients.Caller.SendAsync("CallError", "Не удалось определить отправителя");
                return;
            }

            try
            {
                var call = await _callService.CreateCallAsync(caller, callee, type);
                Console.WriteLine($"📞 Звонок от {caller} к {callee}");

                if (_userConnections.TryGetValue(callee, out var receiverConnectionId))
                {
                    await Clients.Client(receiverConnectionId).SendAsync("IncomingCall", call);
                }

                await Clients.Caller.SendAsync("CallInitiated", call);
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("CallError", ex.Message);
            }
        }

        public async Task AcceptCall(int callId)
        {
            var user = GetUsername();
            if (string.IsNullOrEmpty(user)) return;

            try
            {
                var call = await _callService.AcceptCallAsync(callId, user);
                if (call == null)
                {
                    await Clients.Caller.SendAsync("CallError", "Звонок не найден");
                    return;
                }

                if (_userConnections.TryGetValue(call.Caller, out var callerConnectionId))
                {
                    await Clients.Client(callerConnectionId).SendAsync("CallAccepted", call);
                }

                await Clients.Caller.SendAsync("CallConnected", call);
                Console.WriteLine($"📞 Звонок {callId} принят пользователем {user}");
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("CallError", ex.Message);
            }
        }

        public async Task DeclineCall(int callId)
        {
            var user = GetUsername();
            if (string.IsNullOrEmpty(user)) return;

            try
            {
                var call = await _callService.DeclineCallAsync(callId, user);
                if (call == null)
                {
                    await Clients.Caller.SendAsync("CallError", "Звонок не найден");
                    return;
                }

                if (_userConnections.TryGetValue(call.Caller, out var callerConnectionId))
                {
                    await Clients.Client(callerConnectionId).SendAsync("CallDeclined", call);
                }

                await Clients.Caller.SendAsync("CallEnded", call);
                Console.WriteLine($"📞 Звонок {callId} отклонён пользователем {user}");
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("CallError", ex.Message);
            }
        }

        public async Task EndCall(int callId)
        {
            var user = GetUsername();
            if (string.IsNullOrEmpty(user)) return;

            try
            {
                var call = await _callService.EndCallAsync(callId, user);
                if (call == null)
                {
                    await Clients.Caller.SendAsync("CallError", "Звонок не найден");
                    return;
                }

                if (_userConnections.TryGetValue(call.Caller, out var callerConnectionId))
                {
                    await Clients.Client(callerConnectionId).SendAsync("CallEnded", call);
                }

                if (_userConnections.TryGetValue(call.Callee, out var calleeConnectionId))
                {
                    await Clients.Client(calleeConnectionId).SendAsync("CallEnded", call);
                }

                Console.WriteLine($"📞 Звонок {callId} завершён пользователем {user}");
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("CallError", ex.Message);
            }
        }

        public async Task SendCallSignal(string to, string signal, int callId)
        {
            var from = GetUsername();
            if (string.IsNullOrEmpty(from)) return;

            if (_userConnections.TryGetValue(to, out var receiverConnectionId))
            {
                await Clients.Client(receiverConnectionId).SendAsync("CallSignal", new
                {
                    From = from,
                    Signal = signal,
                    CallId = callId
                });
            }
        }
    }
}