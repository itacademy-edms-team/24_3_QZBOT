using System.Text.Json;
using Backend.Application.Analysis;
using Backend.Application.Documents;
using Backend.Data;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Storage.Analysis;

public sealed class EfAnalysisHistoryStore(ApplicationDbContext db) : IAnalysisHistoryStore
{
    public async Task<List<AnalysisEntry<AiAnalysis>>> DocumentsAsync(string ownerId, Guid id, CancellationToken cancel) =>
        (await ReadAsync<AiAnalysis>(db.AnalysisRuns.Where(run => run.DocumentId == id &&
            db.Documents.Any(document => document.Id == id && document.OwnerId == ownerId)), cancel))
            .Where(entry => AnalysisHistoryService.HasEvidence(entry.Result)).ToList();

    public async Task<List<AnalysisEntry<CaseAnalysis>>> CasesAsync(string ownerId, Guid id, CancellationToken cancel) =>
        (await ReadAsync<CaseAnalysis>(db.AnalysisRuns.Where(run => run.CaseId == id &&
            db.CourtCases.Any(item => item.Id == id && item.OwnerId == ownerId)), cancel))
            .Where(entry => entry.Result.Documents.Any(item => item.Result is not null &&
                AnalysisHistoryService.HasEvidence(item.Result))).ToList();

    private static async Task<List<AnalysisEntry<T>>> ReadAsync<T>(
        IQueryable<AnalysisRun> query, CancellationToken cancel)
    {
        var rows = await query.AsNoTracking().OrderByDescending(run => run.CreatedAt)
            .ThenByDescending(run => run.Id).ToListAsync(cancel);
        return rows.Select(run => new AnalysisEntry<T>(run.Id, run.CreatedAt,
            JsonSerializer.Deserialize<T>(run.ResultJson)!)).ToList();
    }

    public async Task<AnalysisEntry<T>> SaveAsync<T>(Guid? documentId, Guid? caseId, T result, CancellationToken cancel)
    {
        var run = new AnalysisRun
        {
            DocumentId = documentId, CaseId = caseId, ResultJson = JsonSerializer.Serialize(result)
        };
        db.AnalysisRuns.Add(run);
        await db.SaveChangesAsync(cancel);
        return new(run.Id, run.CreatedAt, result);
    }
}
