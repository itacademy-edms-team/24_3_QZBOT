using Backend.Models;

namespace Backend.Application.Statuses;

public interface ICourtCaseStatusStore
{
    Task<List<CourtCaseStatus>> ListAsync(string ownerId, CancellationToken cancellationToken);

    Task<bool> TryAddAsync(CourtCaseStatus status, CancellationToken cancellationToken);
}
