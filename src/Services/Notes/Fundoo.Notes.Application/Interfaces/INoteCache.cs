using Fundoo.Notes.Application.DTOs.Notes;

namespace Fundoo.Notes.Application.Interfaces
{
    public interface INoteCache
    {
        Task<NoteResponse?> GetAsync(Guid noteId, Guid userId, CancellationToken cancellationToken);
        Task SetAsync(Guid noteId, Guid userId, NoteResponse note, CancellationToken cancellationToken);
        Task RemoveAsync(Guid noteId, Guid userId, CancellationToken cancellationToken);
    }
}
