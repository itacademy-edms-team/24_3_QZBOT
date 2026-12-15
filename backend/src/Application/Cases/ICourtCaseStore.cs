using Backend.Models;

namespace Backend.Application.Cases
{

    public interface ICourtCaseStore
    {
        Task AddAsync(CourtCase courtCase, CancellationToken cancellationToken);
        Task<List<CourtCaseSummary>> ListAsync(string ownerId, CancellationToken cancellationToken);
        Task<CourtCaseSummary?> GetByIdAsync(string ownerId, Guid caseId, CancellationToken cancellationToken);
        Task<bool> SetStatusAsync(string ownerId, Guid caseId, Guid statusId, CancellationToken cancellationToken);
        Task<List<CaseDocument>?> ListDocumentsAsync(string ownerId, Guid caseId, CancellationToken cancellationToken);
        Task<AttachDocumentResult> AttachDocumentAsync(
            string ownerId, Guid caseId, Guid documentId, CancellationToken cancellationToken);
        Task<bool> DetachDocumentAsync(
            string ownerId, Guid caseId, Guid documentId, CancellationToken cancellationToken);
    }
}
