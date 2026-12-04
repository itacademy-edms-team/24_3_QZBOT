using Backend.Application.Cases;
using Backend.Data;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Storage.Cases;

public sealed class EfCourtCaseStore(ApplicationDbContext db) : ICourtCaseStore
{
    public async Task AddAsync(
        CourtCase courtCase,
        CancellationToken cancellationToken)
    {
        db.CourtCases.Add(courtCase);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<List<CourtCase>> ListAsync(string ownerId, CancellationToken cancellationToken) =>
        OwnedCases(ownerId)
            .OrderByDescending(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);

    public Task<CourtCase?> GetByIdAsync(string ownerId, Guid caseId, CancellationToken cancellationToken) =>
        OwnedCases(ownerId).FirstOrDefaultAsync(item => item.Id == caseId, cancellationToken);

    public Task<List<CaseDocument>?> ListDocumentsAsync(string ownerId, Guid caseId, CancellationToken cancellationToken) =>
        OwnedCases(ownerId)
            .Where(courtCase => courtCase.Id == caseId)
            .Select(courtCase => courtCase.Documents
            .Where(document => document.OwnerId == ownerId)
            .OrderByDescending(document => document.UploadedAt)
            .ThenBy(document => document.Id)
            .Select(document => new CaseDocument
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
            })
            .ToList())
        .FirstOrDefaultAsync(cancellationToken);

    public async Task<AttachDocumentResult> AttachDocumentAsync(
        string ownerId, Guid caseId, Guid documentId, CancellationToken cancellationToken)
    {
        var documents = DocumentsForOwnedCase(ownerId, caseId, documentId);

        var updated = await documents
            .Where(document => document.CaseId == null || document.CaseId == caseId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(document => document.CaseId, (Guid?)caseId),
                cancellationToken);

        if (updated > 0)
            return AttachDocumentResult.Attached;

        return await documents.AnyAsync(cancellationToken)
            ? AttachDocumentResult.AlreadyAttachedToAnotherCase
            : AttachDocumentResult.NotFound;
    }

    public async Task<bool> DetachDocumentAsync(
        string ownerId, Guid caseId, Guid documentId, CancellationToken cancellationToken)
    {
        var updated = await DocumentsForOwnedCase(ownerId, caseId, documentId)
            .Where(document => document.CaseId == caseId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(document => document.CaseId, (Guid?)null),
                cancellationToken);

        return updated > 0;
    }

    private IQueryable<Document> DocumentsForOwnedCase(
        string ownerId, Guid caseId, Guid documentId) =>
        db.Documents.Where(document =>
            document.Id == documentId &&
            document.OwnerId == ownerId &&
            db.CourtCases.Any(courtCase =>
                courtCase.Id == caseId && courtCase.OwnerId == ownerId));

    private IQueryable<CourtCase> OwnedCases(string ownerId) =>
        db.CourtCases.AsNoTracking().Where(item => item.OwnerId == ownerId);
}
