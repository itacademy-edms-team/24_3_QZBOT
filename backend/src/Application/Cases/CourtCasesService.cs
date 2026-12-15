using Backend.Models;

namespace Backend.Application.Cases;

public sealed class CourtCaseService(ICourtCaseStore store)
{
    public async Task<CourtCase> CreateAsync(string ownerId, string title, CancellationToken cancellationToken)
    {
        var courtCase = new CourtCase
        {
            OwnerId = ownerId,
            Title = title.Trim(),
            StatusId = CourtCaseStatus.InProgressId
        };

        await store.AddAsync(courtCase, cancellationToken);
        return courtCase;
    }

    public Task<List<CourtCase>> ListAsync(string ownerId, CancellationToken cancellationToken) =>
        store.ListAsync(ownerId, cancellationToken);

    public Task<CourtCase?> GetByIdAsync(string ownerId, Guid caseId, CancellationToken cancellationToken) =>
        store.GetByIdAsync(ownerId, caseId, cancellationToken);

    public Task<List<CaseDocument>?> ListDocumentsAsync(string ownerId, Guid caseId, CancellationToken cancellationToken) =>
        store.ListDocumentsAsync(ownerId, caseId, cancellationToken);

    public Task<AttachDocumentResult> AttachDocumentAsync(
        string ownerId, Guid caseId, Guid documentId, CancellationToken cancellationToken) =>
        store.AttachDocumentAsync(ownerId, caseId, documentId, cancellationToken);

    public Task<bool> DetachDocumentAsync(
        string ownerId, Guid caseId, Guid documentId, CancellationToken cancellationToken) =>
        store.DetachDocumentAsync(ownerId, caseId, documentId, cancellationToken);
}
