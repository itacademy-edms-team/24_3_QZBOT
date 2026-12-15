using Backend.Models;

namespace Backend.Application.Statuses;

public enum CreateCourtCaseStatusError
{
    InvalidName,
    DuplicateName
}

public sealed class CourtCaseStatusService(ICourtCaseStatusStore store)
{
    public Task<List<CourtCaseStatus>> ListAsync(string ownerId, CancellationToken cancellationToken) =>
        store.ListAsync(ownerId, cancellationToken);

    public async Task<(CourtCaseStatus? Status, CreateCourtCaseStatusError? Error)> CreateAsync(
        string ownerId, string name, CancellationToken cancellationToken)
    {
        var trimmedName = name.Trim();
        var normalizedName = trimmedName.ToUpperInvariant();
        if (trimmedName.Length is 0 or > CourtCaseStatus.MaxNameLength ||
            normalizedName.Length > CourtCaseStatus.MaxNameLength)
            return (null, CreateCourtCaseStatusError.InvalidName);

        if (string.Equals(trimmedName, CourtCaseStatus.InProgressName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(trimmedName, CourtCaseStatus.CompletedName, StringComparison.OrdinalIgnoreCase))
            return (null, CreateCourtCaseStatusError.DuplicateName);

        var status = new CourtCaseStatus
        {
            OwnerId = ownerId,
            Name = trimmedName,
            NormalizedName = normalizedName
        };

        return await store.TryAddAsync(status, cancellationToken)
            ? (status, null)
            : (null, CreateCourtCaseStatusError.DuplicateName);
    }
}
