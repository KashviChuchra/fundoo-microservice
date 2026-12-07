using System.Text.Json;
using Fundoo.Notes.Application.DTOs.Notes;
using Fundoo.Notes.Application.Interfaces;
using Microsoft.Extensions.Caching.Distributed;

namespace Fundoo.Notes.Infrastructure.Data
{
    public sealed class RedisNoteCache : INoteCache
    {
        private static readonly DistributedCacheEntryOptions CacheOptions = new()
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
        };

        private readonly IDistributedCache _distributedCache;

        public RedisNoteCache(IDistributedCache distributedCache)
        {
            _distributedCache = distributedCache;
        }

        public async Task<NoteResponse?> GetAsync(Guid noteId, Guid userId, CancellationToken cancellationToken)
        {
            var value = await _distributedCache.GetStringAsync(GetKey(noteId, userId), cancellationToken);
            return value is null ? null : JsonSerializer.Deserialize<NoteResponse>(value);
        }

        public Task SetAsync(Guid noteId, Guid userId, NoteResponse note, CancellationToken cancellationToken)
        {
            var value = JsonSerializer.Serialize(note);
            return _distributedCache.SetStringAsync(GetKey(noteId, userId), value, CacheOptions, cancellationToken);
        }

        public Task RemoveAsync(Guid noteId, Guid userId, CancellationToken cancellationToken)
        {
            return _distributedCache.RemoveAsync(GetKey(noteId, userId), cancellationToken);
        }

        private static string GetKey(Guid noteId, Guid userId) => $"notes:by-id:{userId:N}:{noteId:N}";
    }
}
