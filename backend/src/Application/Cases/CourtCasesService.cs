using Backend.Models;

namespace Backend.Application.Cases;

public sealed class CourtCaseService(ICourtCaseStore store)
{
    public async Task<CourtCase> CreateAsync(string ownerId, string title, CancellationToken cancellationToken)
    {
        var courtCase = new CourtCase
        {
            OwnerId = ownerId,
            Title = title.Trim()
        };

        await store.AddAsync(courtCase, cancellationToken);
        return courtCase;
    }
}