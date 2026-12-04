using Backend.Models;

namespace Backend.Application.Cases
{

    public interface ICourtCaseStore
    {
        Task AddAsync(CourtCase courtCase, CancellationToken cancellationToken);
        Task<List<CourtCase>> ListAsync(string ownerId, CancellationToken cancellationToken);
        Task<CourtCase?> GetByIdAsync(string ownerId, Guid caseId, CancellationToken cancellationToken);
        Task<List<CaseDocument>?> ListDocumentsAsync(string ownerId, Guid caseId, CancellationToken cancellationToken);
        Task<AttachDocumentResult> AttachDocumentAsync(
            string ownerId, Guid caseId, Guid documentId, CancellationToken cancellationToken);
        Task<bool> DetachDocumentAsync(
            string ownerId, Guid caseId, Guid documentId, CancellationToken cancellationToken);
    }
}