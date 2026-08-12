using CheburChat.Donain;
using CheburChat.Application.Interfaces;
using CheburChat.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace CheburChat.Application.Services
{
    public class CallService
    {
        private readonly IChChatDbContext _context;

        public CallService(IChChatDbContext context)
        {
            _context = context;
        }

        public async Task<CallResponseDto> CreateCallAsync(string caller, string callee, CallType type)
        {
            var exists = await _context.Users.AnyAsync(u => u.UserName == callee);
            if (!exists)
                throw new InvalidOperationException($"Пользователь '{callee}' не найден");

            var call = new Call
            {
                Caller = caller,
                Callee = callee,
                Type = type,
                Status = CallStatus.Ringing,
                RoomId = Guid.NewGuid().ToString(),
                CreateTime = DateTime.UtcNow
            };

            await _context.Calls.AddAsync(call);
            await _context.SaveChangesAsync();

            return new CallResponseDto
            {
                Id = call.Id,
                Caller = call.Caller,
                Callee = call.Callee,
                Type = call.Type,
                Status = call.Status,
                RoomId = call.RoomId,
                CreateTime = call.CreateTime
            };
        }

        public async Task<CallResponseDto?> AcceptCallAsync(int callId, string user)
        {
            var call = await _context.Calls.FindAsync(callId);
            if (call == null || call.Callee != user)
                return null;

            call.Status = CallStatus.Connected;
            call.StartedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return await MapToResponse(call);
        }

        public async Task<CallResponseDto?> EndCallAsync(int callId, string user)
        {
            var call = await _context.Calls.FindAsync(callId);
            if (call == null || (call.Caller != user && call.Callee != user))
                return null;

            call.Status = CallStatus.Ended;
            call.EndedAt = DateTime.UtcNow;
            call.Duration = (int?)(call.EndedAt - call.StartedAt)?.TotalSeconds ?? 0;

            await _context.SaveChangesAsync();

            return await MapToResponse(call);
        }

        public async Task<CallResponseDto?> DeclineCallAsync(int callId, string user)
        {
            var call = await _context.Calls.FindAsync(callId);
            if (call == null || call.Callee != user)
                return null;

            call.Status = CallStatus.Declined;
            call.EndedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return await MapToResponse(call);
        }

        public async Task<CallResponseDto?> GetCallByIdAsync(int callId)
        {
            var call = await _context.Calls.FindAsync(callId);
            return call != null ? await MapToResponse(call) : null;
        }

        private async Task<CallResponseDto> MapToResponse(Call call)
        {
            return new CallResponseDto
            {
                Id = call.Id,
                Caller = call.Caller,
                Callee = call.Callee,
                Type = call.Type,
                Status = call.Status,
                RoomId = call.RoomId,
                CreateTime = call.CreateTime,
                StartedAt = call.StartedAt
            };
        }
    }
}