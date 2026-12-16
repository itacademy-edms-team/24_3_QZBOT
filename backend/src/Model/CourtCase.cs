namespace Backend.Models;

public sealed class CourtCase
{
    private CourtCase() { }

    public CourtCase(string ownerId, string title)
    {
        OwnerId = ownerId;
        Title = title.Trim();
        StatusId = CourtCaseStatus.InProgressId;
    }

    public Guid Id { get; set; } = Guid.NewGuid();

    public string OwnerId { get; private set; } = null!;

    public string Title { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<Document> Documents { get; } = new List<Document>();

    public Guid StatusId { get; set; }
}
