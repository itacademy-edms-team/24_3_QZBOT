namespace Backend.Models;

public sealed class CourtCaseStatus
{
    public const int MaxNameLength = 50;
    public const string InProgressName = "В процессе";
    public const string CompletedName = "Завершено";

    public const int InProgressId = 1;
    public const int CompletedId = 2;

    public int Id { get; set; }

    public string? OwnerId { get; set; }

    public required string Name { get; set; }

    public required string NormalizedName { get; set; }
}
