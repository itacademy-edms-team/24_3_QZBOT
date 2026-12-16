using Backend.Models;

namespace Backend.Application.Cases
{

    public interface ICourtCaseRepository
    {
        Task AddAsync(CourtCase courtCase, CancellationToken cancel);
        Task<List<CourtCaseSummary>> ListAsync(string ownerId, CancellationToken cancel);
        Task<CourtCaseSummary?> GetByIdAsync(string ownerId, Guid caseId, CancellationToken cancel);
        Task<bool> SetStatusAsync(string ownerId, Guid caseId, Guid statusId, CancellationToken cancel);
        Task<List<CaseDocument>?> ListDocumentsAsync(string ownerId, Guid caseId, CancellationToken cancel);
        Task<AttachDocumentResult> AttachDocumentAsync(
            string ownerId, Guid caseId, Guid documentId, CancellationToken cancel);
        Task<bool> DetachDocumentAsync(
            string ownerId, Guid caseId, Guid documentId, CancellationToken cancel);
    }
}
