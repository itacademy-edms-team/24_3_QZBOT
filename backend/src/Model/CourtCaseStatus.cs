namespace Backend.Models;

public sealed class CourtCaseStatus
{
    public const int MaxNameLength = 50;
    public const string InProgressName = "В процессе";
    public const string CompletedName = "Завершено";

    public static readonly Guid InProgressId = new("7a69dca8-426d-4c62-9aa4-a1b306577a3f");
    public static readonly Guid CompletedId = new("f7fdf715-5690-4fc6-9bd3-d65b7fe23f66");

    public Guid Id { get; set; } = Guid.NewGuid();

    public string? OwnerId { get; set; }

    public required string Name { get; set; }

    public required string NormalizedName { get; set; }
}
