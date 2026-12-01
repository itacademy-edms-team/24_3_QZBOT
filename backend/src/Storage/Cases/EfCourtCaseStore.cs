using Backend.Application.Cases;
using Backend.Data;
using Backend.Models;

namespace Backend.Storage.Cases;

public sealed class EfCourtCaseStore(ApplicationDbContext db) : ICourtCaseStore
{
    public async Task AddAsync(
        CourtCase courtCase,
        CancellationToken cancellationToken)
    {
        db.CourtCases.Add(courtCase);
        await db.SaveChangesAsync(cancellationToken);
    }
}