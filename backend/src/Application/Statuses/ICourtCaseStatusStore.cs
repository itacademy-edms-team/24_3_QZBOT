using Backend.Models;

namespace Backend.Application.Statuses;

public interface ICourtCaseStatusStore
{
    Task<List<CourtCaseStatus>> ListAsync(string ownerId, CancellationToken cancel);

    Task<bool> TryAddAsync(CourtCaseStatus status, CancellationToken cancel);
}
