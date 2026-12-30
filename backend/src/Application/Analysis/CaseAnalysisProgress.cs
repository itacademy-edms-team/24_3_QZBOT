using System.Collections.Concurrent;

namespace Backend.Application.Analysis;

public sealed record CaseAnalysisProgress(int Total, int Processed, int Successful, string? CurrentDocument);

public sealed class CaseAnalysisProgressStore
{
    private readonly ConcurrentDictionary<(string Owner, Guid CaseId, Guid RunId), CaseAnalysisProgress> runs = new();

    public void Set(string owner, Guid caseId, Guid runId, CaseAnalysisProgress progress) =>
        runs[(owner, caseId, runId)] = progress;

    public CaseAnalysisProgress? Get(string owner, Guid caseId, Guid runId) =>
        runs.TryGetValue((owner, caseId, runId), out var progress) ? progress : null;

    public void Remove(string owner, Guid caseId, Guid runId) =>
        runs.TryRemove((owner, caseId, runId), out _);
}
