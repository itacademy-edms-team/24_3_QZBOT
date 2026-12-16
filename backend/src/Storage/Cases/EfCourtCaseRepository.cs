using Backend.Application.Cases;
using Backend.Data;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Storage.Cases;

public sealed class EfCourtCaseRepository(ApplicationDbContext db) : ICourtCaseRepository
{
    public async Task AddAsync(
        CourtCase courtCase,
        CancellationToken cancel)
    {
        db.CourtCases.Add(courtCase);
        await db.SaveChangesAsync(cancel);
    }

    public Task<List<CourtCaseSummary>> ListAsync(string ownerId, CancellationToken cancel) =>
        CaseSummaries(ownerId)
            .OrderByDescending(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .ToListAsync(cancel);

    public Task<CourtCaseSummary?> GetByIdAsync(string ownerId, Guid caseId, CancellationToken cancel) =>
        CaseSummaries(ownerId).FirstOrDefaultAsync(item => item.Id == caseId, cancel);

    public async Task<bool> SetStatusAsync(
        string ownerId, Guid caseId, Guid statusId, CancellationToken cancel)
    {
        var updated = await OwnedCases(ownerId)
            .Where(item => item.Id == caseId && db.CourtCaseStatuses.Any(status =>
                status.Id == statusId && (status.OwnerId == null || status.OwnerId == ownerId)))
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.StatusId, statusId), cancel);

        return updated > 0;
    }

    public Task<List<CaseDocument>?> ListDocumentsAsync(string ownerId, Guid caseId, CancellationToken cancel) =>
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
        .FirstOrDefaultAsync(cancel);

    public async Task<AttachDocumentResult> AttachDocumentAsync(
        string ownerId, Guid caseId, Guid documentId, CancellationToken cancel)
    {
        var documents = DocumentsForOwnedCase(ownerId, caseId, documentId);

        var updated = await documents
            .Where(document => document.CaseId == null || document.CaseId == caseId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(document => document.CaseId, (Guid?)caseId),
                cancel);

        if (updated > 0)
            return AttachDocumentResult.Attached;

        return await documents.AnyAsync(cancel)
            ? AttachDocumentResult.AlreadyAttachedToAnotherCase
            : AttachDocumentResult.NotFound;
    }

    public async Task<bool> DetachDocumentAsync(
        string ownerId, Guid caseId, Guid documentId, CancellationToken cancel)
    {
        var updated = await DocumentsForOwnedCase(ownerId, caseId, documentId)
            .Where(document => document.CaseId == caseId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(document => document.CaseId, (Guid?)null),
                cancel);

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

    private IQueryable<CourtCaseSummary> CaseSummaries(string ownerId) =>
        from courtCase in OwnedCases(ownerId)
        join status in db.CourtCaseStatuses on courtCase.StatusId equals status.Id
        select new CourtCaseSummary
        {
            Id = courtCase.Id,
            Title = courtCase.Title,
            CreatedAt = courtCase.CreatedAt,
            StatusId = status.Id,
            StatusName = status.Name
        };
}
