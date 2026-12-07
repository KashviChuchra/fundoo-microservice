using Fundoo.Notes.Application.DTOs.Notes;
using Fundoo.Notes.Application.Interfaces;
using Fundoo.Notes.Domain.Entities;

namespace Fundoo.Notes.Application.Services
{
    public class NoteService : INoteService
    {
        private readonly INoteRepository _noteRepository;
        private readonly INoteCache _noteCache;

        public NoteService(INoteRepository noteRepository, INoteCache noteCache)
        {
            _noteRepository = noteRepository;
            _noteCache = noteCache;
        }

        public async Task<NoteResponse> CreateAsync(Guid userId,CreateNoteRequest request,CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.Title))
            {
                throw new ArgumentException("Note title is required.");
            }
            var note = new Note
            {
                Id = Guid.NewGuid(), // guid created 
                UserId = userId,
                Title = request.Title.Trim(),
                Content = request.Content,
                Color = string.IsNullOrWhiteSpace(request.Color) ? "#FFFFFF" : request.Color.Trim(),
                IsPinned = request.IsPinned,
                IsArchived = false,
                IsTrashed = false,
                CreatedAtUtc = GetDatabasePrecisionUtcNow(),
                UpdatedAtUtc = GetDatabasePrecisionUtcNow()
            };

            var createdNote = await _noteRepository.CreateAsync(note, cancellationToken);
            return MapToResponse(createdNote);
        }
        public async Task<IReadOnlyList<NoteResponse>> GetActiveNotesAsync(Guid userId,CancellationToken cancellationToken)
        {
            var notes = await _noteRepository.GetActiveNotesAsync(userId,cancellationToken);
            return notes.Select(MapToResponse).ToList();
        }
        public async Task<IReadOnlyList<NoteResponse>> GetArchivedNotesAsync(Guid userId,CancellationToken cancellationToken)
        {
            var notes = await _noteRepository.GetArchivedNotesAsync(userId,cancellationToken);
            return notes.Select(MapToResponse).ToList();
        }
        public async Task<IReadOnlyList<NoteResponse>> GetTrashedNotesAsync(Guid userId,CancellationToken cancellationToken)
        {
            var notes = await _noteRepository.GetTrashedNotesAsync(userId,cancellationToken);
            return notes.Select(MapToResponse).ToList();
        }
        public async Task<NoteResponse?> GetByIdAsync(Guid id,Guid userId,CancellationToken cancellationToken)
        {
            var cachedNote = await _noteCache.GetAsync(id, userId, cancellationToken);
            if (cachedNote is not null) return cachedNote;

            var note = await _noteRepository.GetByIdAsync(id,userId,cancellationToken);
            if (note is null) return null;

            var response = MapToResponse(note);
            // Keep collaborator reads uncached so revoking access takes effect immediately.
            if (note.UserId == userId)
            {
                await _noteCache.SetAsync(id, userId, response, cancellationToken);
            }
            return response;
        }
        // if request updated time != nOT DB updated time
        public async Task<NoteResponse?> UpdateAsync(Guid id,Guid userId,UpdateNoteRequest request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.Title))
            {
                throw new ArgumentException("Note title is required.");
            }

            if (request.ExpectedUpdatedAtUtc == default)
            {
                throw new ArgumentException("ExpectedUpdatedAtUtc is required. Use the timestamp returned when the note was opened.");
         
            }
            var note = await _noteRepository.GetByIdAsync(id,userId,cancellationToken);
            if (note is null)
            {
                return null;
            }

            if (note.UpdatedAtUtc != request.ExpectedUpdatedAtUtc)
            {
                throw new NoteConcurrencyException(note.UpdatedAtUtc);
            }

            if (note.IsTrashed)
            {
                return null;
            }

            var expectedUpdatedAtUtc = request.ExpectedUpdatedAtUtc;
            note.Title = request.Title.Trim();
            note.Content = request.Content;
            note.Color = string.IsNullOrWhiteSpace(request.Color) ? "#FFFFFF" : request.Color.Trim();
            note.IsPinned = request.IsPinned;
            note.UpdatedAtUtc = GetDatabasePrecisionUtcNow();

            var updatedAtUtc = await _noteRepository.UpdateAsync(note,userId,expectedUpdatedAtUtc,cancellationToken);

            if (updatedAtUtc is null)
            {
                var latest = await _noteRepository.GetByIdAsync(id, userId, cancellationToken);
                if (latest is not null)
                {
                    throw new NoteConcurrencyException(latest.UpdatedAtUtc);
                }
                return null;
            }

            note.UpdatedAtUtc = updatedAtUtc.Value;

            await _noteCache.RemoveAsync(id, note.UserId, cancellationToken);

            return MapToResponse(note);
        }

        public Task<bool> DeleteAsync(Guid id,Guid userId,CancellationToken cancellationToken)
        {
            return UpdateAndInvalidateAsync(id, userId,
                () => _noteRepository.DeleteAsync(id,userId,cancellationToken), cancellationToken);
        }
        public Task<bool> ArchiveAsync(Guid id,Guid userId,CancellationToken cancellationToken)
        {
            return UpdateAndInvalidateAsync(id, userId,
                () => _noteRepository.SetArchivedAsync(id,userId,true,cancellationToken), cancellationToken);
        }
        public Task<bool> UnarchiveAsync(Guid id,Guid userId,CancellationToken cancellationToken)
        {
            return UpdateAndInvalidateAsync(id, userId,
                () => _noteRepository.SetArchivedAsync(id,userId,false,cancellationToken), cancellationToken);
        }
        public Task<bool> TrashAsync(Guid id,Guid userId,CancellationToken cancellationToken)
        {
            return UpdateAndInvalidateAsync(id, userId,
                () => _noteRepository.SetTrashedAsync(id,userId,true,cancellationToken), cancellationToken);
        }
        public Task<bool> RestoreAsync(Guid id,Guid userId,CancellationToken cancellationToken)
        {
            return UpdateAndInvalidateAsync(id, userId,
                () => _noteRepository.SetTrashedAsync(id,userId,false,cancellationToken), cancellationToken);
        }
        public Task<bool> PinAsync(Guid id,Guid userId,CancellationToken cancellationToken)
        {
            return UpdateAndInvalidateAsync(id, userId,
                () => _noteRepository.SetPinnedAsync(id,userId,true,cancellationToken), cancellationToken);
        }
        public Task<bool> UnpinAsync(Guid id,Guid userId,CancellationToken cancellationToken)
        {
            return UpdateAndInvalidateAsync(id, userId,
                () => _noteRepository.SetPinnedAsync(id,userId,false,cancellationToken), cancellationToken);
        }
        public async Task<bool> AddCollaboratorAsync(Guid noteId, Guid ownerId, Guid collaboratorId, CancellationToken cancellationToken)
        {
            if (ownerId == collaboratorId) throw new ArgumentException("The note owner is already authorized.");
            var added = await _noteRepository.AddCollaboratorAsync(noteId, ownerId, collaboratorId, cancellationToken);
            if (added) await _noteCache.RemoveAsync(noteId, ownerId, cancellationToken);
            return added;
        }
        public async Task<bool> RemoveCollaboratorAsync(Guid noteId, Guid ownerId, Guid collaboratorId, CancellationToken cancellationToken)
        {
            var removed = await _noteRepository.RemoveCollaboratorAsync(noteId, ownerId, collaboratorId, cancellationToken);
            if (removed) await _noteCache.RemoveAsync(noteId, ownerId, cancellationToken);
            return removed;
        }
        public Task<IReadOnlyList<Guid>?> GetCollaboratorsAsync(Guid noteId, Guid ownerId, CancellationToken cancellationToken)
        {
            return _noteRepository.GetCollaboratorsAsync(noteId, ownerId, cancellationToken);
        }

        
        
        
        // ------------------Helper Methods ---------------------------------------

        private async Task<bool> UpdateAndInvalidateAsync(Guid noteId, Guid actorId, Func<Task<bool>> update, CancellationToken cancellationToken)
        {
            var note = await _noteRepository.GetByIdAsync(noteId, actorId, cancellationToken);
            var updated = await update();
            if (updated && note is not null)
            {
                await _noteCache.RemoveAsync(noteId, note.UserId, cancellationToken);
            }
            return updated;
        }

        // map entity into notes response
        private static NoteResponse MapToResponse(Note note)
        {
            return new NoteResponse
            {
                Id = note.Id,
                UserId = note.UserId,
                Title = note.Title,
                Content = note.Content,
                Color = note.Color,
                IsPinned = note.IsPinned,
                IsArchived = note.IsArchived,
                IsTrashed = note.IsTrashed,
                CreatedAtUtc = note.CreatedAtUtc,
                UpdatedAtUtc = note.UpdatedAtUtc,
                LabelIds = note.NoteLabels.Select(noteLabel => noteLabel.LabelId).ToList()
            };
        }

        // to avoid incorrect concurrency comparisons.
        private static DateTime GetDatabasePrecisionUtcNow()
        {
            // in .net, date time stores time using ticks. 1 tick =100 nanosecs, 10 ticks=1microsecond
            // DateTime.UtcNow = fractional number of microseconds
            // PostgreSQL      = store timestamps with microsecond precision
            var now = DateTime.UtcNow;
            return new DateTime(now.Ticks - now.Ticks % 10, DateTimeKind.Utc);  // removes extra ticks
        }
    }

    public sealed class NoteConcurrencyException : Exception
    {
        public DateTime CurrentUpdatedAtUtc { get; }
        public NoteConcurrencyException(DateTime currentUpdatedAtUtc) : base("The note was changed after you opened it. Reload the latest version before saving.")
        {
            CurrentUpdatedAtUtc = currentUpdatedAtUtc;
        }
    }
}
