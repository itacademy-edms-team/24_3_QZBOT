using Backend.Models;

namespace Backend.Application.Cases;

public sealed class CourtCaseService(ICourtCaseStore store)
{
    public async Task<CourtCaseSummary> CreateAsync(string ownerId, string title, CancellationToken cancellationToken)
    {
        var courtCase = new CourtCase
        {
            OwnerId = ownerId,
            Title = title.Trim(),
            StatusId = CourtCaseStatus.InProgressId
        };

        await store.AddAsync(courtCase, cancellationToken);
        return new CourtCaseSummary
        {
            Id = courtCase.Id,
            Title = courtCase.Title,
            CreatedAt = courtCase.CreatedAt,
            StatusId = courtCase.StatusId,
            StatusName = CourtCaseStatus.InProgressName
        };
    }

    public Task<List<CourtCaseSummary>> ListAsync(string ownerId, CancellationToken cancellationToken) =>
        store.ListAsync(ownerId, cancellationToken);

    public Task<CourtCaseSummary?> GetByIdAsync(string ownerId, Guid caseId, CancellationToken cancellationToken) =>
        store.GetByIdAsync(ownerId, caseId, cancellationToken);

    public Task<bool> SetStatusAsync(string ownerId, Guid caseId, Guid statusId, CancellationToken cancellationToken) =>
        store.SetStatusAsync(ownerId, caseId, statusId, cancellationToken);

    public Task<List<CaseDocument>?> ListDocumentsAsync(string ownerId, Guid caseId, CancellationToken cancellationToken) =>
        store.ListDocumentsAsync(ownerId, caseId, cancellationToken);

    public Task<AttachDocumentResult> AttachDocumentAsync(
        string ownerId, Guid caseId, Guid documentId, CancellationToken cancellationToken) =>
        store.AttachDocumentAsync(ownerId, caseId, documentId, cancellationToken);

    public Task<bool> DetachDocumentAsync(
        string ownerId, Guid caseId, Guid documentId, CancellationToken cancellationToken) =>
        store.DetachDocumentAsync(ownerId, caseId, documentId, cancellationToken);
}
