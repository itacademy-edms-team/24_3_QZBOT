using System.ComponentModel.DataAnnotations;

namespace Backend.Contracts;

public sealed class ForgotPasswordDto
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; init; } = string.Empty;
}
