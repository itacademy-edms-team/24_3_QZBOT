using Backend.Application.Statuses;
using Backend.Data;
using Backend.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Backend.Storage.Statuses;

public sealed class EfCourtCaseStatusStore(ApplicationDbContext db) : ICourtCaseStatusStore
{
    private const string UniqueNameIndex = "IX_CourtCaseStatuses_OwnerId_NormalizedName";

    public Task<List<CourtCaseStatus>> ListAsync(string ownerId, CancellationToken cancellationToken) =>
        db.CourtCaseStatuses.AsNoTracking()
            .Where(status => status.OwnerId == null || status.OwnerId == ownerId)
            .OrderBy(status => status.OwnerId == null ? 0 : 1)
            .ThenBy(status => status.NormalizedName)
            .ThenBy(status => status.Id)
            .ToListAsync(cancellationToken);

    public async Task<bool> TryAddAsync(CourtCaseStatus status, CancellationToken cancellationToken)
    {
        var entry = db.CourtCaseStatuses.Add(status);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: 2601 } sqlException &&
            sqlException.Message.Contains(UniqueNameIndex, StringComparison.Ordinal))
        {
            entry.State = EntityState.Detached;
            return false;
        }
    }
}
