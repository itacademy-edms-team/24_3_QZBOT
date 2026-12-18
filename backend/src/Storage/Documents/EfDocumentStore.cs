using Backend.Application.Documents;
using Backend.Data;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Storage.Documents;

public sealed class EfDocumentStore(ApplicationDbContext db) : IDocumentStore
{
    public Task<List<DocumentMetadata>> ListAsync(
        string ownerId, CancellationToken cancel) =>
        QueryMetadata(ownerId)
            .OrderByDescending(document => document.UploadedAt)
            .ToListAsync(cancel);

    public Task<DocumentMetadata?> GetAsync(
        string ownerId, Guid id, CancellationToken cancel) =>
        QueryMetadata(ownerId)
            .SingleOrDefaultAsync(document => document.Id == id, cancel);

    public Task<Document?> FindAsync(string ownerId, Guid id, CancellationToken cancel) =>
        db.Documents.AsNoTracking().SingleOrDefaultAsync(
            document => document.Id == id && document.OwnerId == ownerId, cancel);

    public async Task AddAsync(Document document, CancellationToken cancel)
    {
        db.Documents.Add(document);
        await db.SaveChangesAsync(cancel);
    }

    public async Task RemoveAsync(Document document, CancellationToken cancel)
    {
        db.Documents.Remove(document);
        await db.SaveChangesAsync(cancel);
    }

    private IQueryable<DocumentMetadata> QueryMetadata(string ownerId) =>
        db.Documents.AsNoTracking()
            .Where(document => document.OwnerId == ownerId)
            .Select(document => new DocumentMetadata
            {
                Id = document.Id,
                CaseId = document.CaseId,
                Note = document.Note ?? (document.ArchiveUpload == null
                    ? null
                    : document.ArchiveUpload.Note),
                ArchiveUploadId = document.ArchiveUploadId,
                OriginalFileName = document.OriginalFileName,
                ContentType = document.ContentType,
                SizeBytes = document.SizeBytes,
                Sha256 = document.Sha256,
                UploadedAt = document.UploadedAt
            });
}
