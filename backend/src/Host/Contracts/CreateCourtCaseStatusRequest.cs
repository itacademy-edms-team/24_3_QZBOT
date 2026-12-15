using System.ComponentModel.DataAnnotations;

namespace Backend.Contracts;

public sealed record CreateCourtCaseStatusRequest([Required] string Name);
