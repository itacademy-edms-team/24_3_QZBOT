using Backend.Models;

namespace Backend.Application.Cases;

public sealed class CourtCaseService(ICourtCaseStore store)
{
    public async Task<CourtCaseSummary> CreateAsync(string ownerId, string title, CancellationToken cancel)
    {
        var courtCase = new CourtCase
        {
            OwnerId = ownerId,
            Title = title.Trim(),
            StatusId = CourtCaseStatus.InProgressId
        };

        await store.AddAsync(courtCase, cancel);
        return new CourtCaseSummary
        {
            Id = courtCase.Id,
            Title = courtCase.Title,
            CreatedAt = courtCase.CreatedAt,
            StatusId = courtCase.StatusId,
            StatusName = CourtCaseStatus.InProgressName
        };
    }

    public Task<List<CourtCaseSummary>> ListAsync(string ownerId, CancellationToken cancel) =>
        store.ListAsync(ownerId, cancel);

    public Task<CourtCaseSummary?> GetByIdAsync(string ownerId, Guid caseId, CancellationToken cancel) =>
        store.GetByIdAsync(ownerId, caseId, cancel);

    public Task<bool> SetStatusAsync(string ownerId, Guid caseId, Guid statusId, CancellationToken cancel) =>
        store.SetStatusAsync(ownerId, caseId, statusId, cancel);

    public Task<List<CaseDocument>?> ListDocumentsAsync(string ownerId, Guid caseId, CancellationToken cancel) =>
        store.ListDocumentsAsync(ownerId, caseId, cancel);

    public Task<AttachDocumentResult> AttachDocumentAsync(
        string ownerId, Guid caseId, Guid documentId, CancellationToken cancel) =>
        store.AttachDocumentAsync(ownerId, caseId, documentId, cancel);

    public Task<bool> DetachDocumentAsync(
        string ownerId, Guid caseId, Guid documentId, CancellationToken cancel) =>
        store.DetachDocumentAsync(ownerId, caseId, documentId, cancel);
}
