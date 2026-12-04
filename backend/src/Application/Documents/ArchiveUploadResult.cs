namespace Backend.Application.Documents;

public sealed class ArchiveUploadResult
{
    public List<DocumentMetadata> Uploaded { get; } = [];
    public List<ArchiveRejection> Rejected { get; } = [];
}

public sealed record ArchiveRejection(string FileName, string Reason);
