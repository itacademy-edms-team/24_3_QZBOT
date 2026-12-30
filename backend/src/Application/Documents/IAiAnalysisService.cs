namespace Backend.Application.Documents;

public interface IAiAnalysisService
{
    Task<AiAnalysis> AnalyzeAsync(Stream stream, string contentType, CancellationToken cancel);
}

public sealed record AiEvidence(string Text, string Quote);
public sealed record AiAnalysis(AiEvidence? Summary, AiEvidence[] Facts, AiEvidence[] Legislation,
    AiEvidence[] Circumstances, AiEvidence[] Contradictions, AiEvidence[] Missing, AiEvidence[] Questions, int OmittedCount);

public sealed class AiAnalysisException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
