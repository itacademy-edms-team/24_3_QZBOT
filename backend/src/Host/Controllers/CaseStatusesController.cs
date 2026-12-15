using System.Security.Claims;
using Backend.Application.Statuses;
using Backend.Contracts;
using Backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Authorize]
[Route("api/case-statuses")]
public sealed class CaseStatusesController(CourtCaseStatusService statuses) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<CourtCaseStatusResponse>>> List(CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId))
            return Unauthorized();

        var items = await statuses.ListAsync(ownerId, cancellationToken);
        return items.Select(status => new CourtCaseStatusResponse(status.Id, status.Name)).ToList();
    }

    [HttpPost]
    public async Task<ActionResult<CourtCaseStatusResponse>> Create(
        CreateCourtCaseStatusRequest request, CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId))
            return Unauthorized();

        var (status, error) = await statuses.CreateAsync(ownerId, request.Name, cancellationToken);
        if (status is not null)
            return StatusCode(StatusCodes.Status201Created, new CourtCaseStatusResponse(status.Id, status.Name));

        return error == CreateCourtCaseStatusError.DuplicateName
            ? Conflict(new { error = "A status with this name already exists." })
            : BadRequest(new { error = $"Status name must contain 1 to {CourtCaseStatus.MaxNameLength} characters." });
    }
}
