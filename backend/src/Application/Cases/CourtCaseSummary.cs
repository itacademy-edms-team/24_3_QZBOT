namespace Backend.Application.Cases;

public sealed record CourtCaseSummary
{
    public required Guid Id { get; init; }
    public required string Title { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required Guid StatusId { get; init; }
    public required string StatusName { get; init; }
}
