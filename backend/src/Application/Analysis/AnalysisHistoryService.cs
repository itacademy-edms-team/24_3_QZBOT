using Backend.Application.Cases;
using Backend.Application.Documents;

namespace Backend.Application.Analysis;

public sealed record AnalysisEntry<T>(Guid Id, DateTimeOffset CreatedAt, T Result);
public sealed record CaseAnalysisItem(Guid DocumentId, string FileName, AiAnalysis? Result, string? Error);
public sealed record CaseAnalysis(CaseAnalysisItem[] Documents);

public interface IAnalysisHistoryStore
{
    Task<List<AnalysisEntry<AiAnalysis>>> DocumentsAsync(string ownerId, Guid id, CancellationToken cancel);
    Task<List<AnalysisEntry<CaseAnalysis>>> CasesAsync(string ownerId, Guid id, CancellationToken cancel);
    Task<AnalysisEntry<T>> SaveAsync<T>(Guid? documentId, Guid? caseId, T result, CancellationToken cancel);
}

public sealed class AnalysisHistoryService(
    DocumentService documents, DocumentQueryService queries, ICourtCaseRepository cases,
    IAiAnalysisService ai, IAnalysisHistoryStore history, CaseAnalysisProgressStore progress)
{
    public async Task<AnalysisEntry<AiAnalysis>?> AnalyzeDocumentAsync(
        string ownerId, Guid id, bool refresh, CancellationToken cancel)
    {
        if (await queries.GetAsync(ownerId, id, cancel) is null) return null;
        if (!refresh)
        {
            var previous = await history.DocumentsAsync(ownerId, id, cancel);
            if (previous.Count > 0) return previous[0];
        }
        var download = await documents.OpenDownloadAsync(ownerId, id, cancel);
        if (download is null) return null;
        await using var stream = download.Value.Stream;
        if (download.Value.ContentType is not ("application/pdf" or
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document"))
            throw new AiAnalysisException(415, "Поддерживаются только PDF и DOCX.");

        var result = await ai.AnalyzeAsync(stream, download.Value.ContentType, cancel);
        if (!HasEvidence(result))
            throw new AiAnalysisException(422, "Модель не вернула подтверждённых сведений. Результат не сохранён.");
        return await history.SaveAsync(id, null, result, cancel);
    }

    public async Task<AnalysisEntry<CaseAnalysis>?> AnalyzeCaseAsync(
        string ownerId, Guid id, bool refresh, Guid runId, CancellationToken cancel)
    {
        var attached = await cases.ListDocumentsAsync(ownerId, id, cancel);
        if (attached is null) return null;
        if (attached.Count == 0) throw new AiAnalysisException(422, "В деле нет документов.");
        if (!refresh)
        {
            var previous = await history.CasesAsync(ownerId, id, cancel);
            var latest = previous.FirstOrDefault();
            if (latest is not null && latest.Result.Documents.All(item => item.Error is null) &&
                latest.Result.Documents.Select(item => item.DocumentId).ToHashSet()
                    .SetEquals(attached.Select(item => item.Id)))
                return latest;
        }
        var results = new List<CaseAnalysisItem>();
        var successful = 0;
        progress.Set(ownerId, id, runId, new(attached.Count, 0, 0, null));
        try
        {
            foreach (var item in attached)
            {
                progress.Set(ownerId, id, runId, new(attached.Count, results.Count, successful, item.OriginalFileName));
                try
                {
                    var result = await AnalyzeDocumentAsync(ownerId, item.Id, refresh, cancel);
                    if (result is not null) successful++;
                    results.Add(new(item.Id, item.OriginalFileName, result?.Result,
                        result is null ? "Документ недоступен." : null));
                }
                catch (AiAnalysisException exception)
                {
                    results.Add(new(item.Id, item.OriginalFileName, null, exception.Message));
                }
                progress.Set(ownerId, id, runId, new(attached.Count, results.Count, successful, null));
            }
            if (successful == 0)
                throw new AiAnalysisException(422, "Ни один документ не обработан. " +
                    string.Join(" ", results.Select(item => item.Error).Distinct()));
            return await history.SaveAsync(null, id, new CaseAnalysis(results.ToArray()), cancel);
        }
        finally
        {
            progress.Remove(ownerId, id, runId);
        }
    }

    public static bool HasEvidence(AiAnalysis result) =>
        result.Summary is not null || result.Facts.Length > 0 || result.Legislation.Length > 0 ||
        result.Circumstances.Length > 0 || result.Contradictions.Length > 0 ||
        result.Missing.Length > 0 || result.Questions.Length > 0;

}
