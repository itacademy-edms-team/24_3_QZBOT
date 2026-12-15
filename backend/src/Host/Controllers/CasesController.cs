using System.Security.Claims;
using Backend.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Backend.Application.Cases;

namespace Backend.Controllers;

[ApiController]
[Authorize]
[Route(BaseRoute)]
public sealed class CasesController(CourtCaseService courtCaseService) : ControllerBase
{
    private const string BaseRoute = "api/cases";

    [HttpPost]
    public async Task<ActionResult<CourtCaseResponse>> Create(
        CreateCourtCaseRequest request,
        CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId)) return Unauthorized();

        var courtCase = await courtCaseService.CreateAsync(
            ownerId, request.Title, cancellationToken);

        return Created($"/{BaseRoute}/{courtCase.Id}", ToResponse(courtCase));
    }

    [HttpGet]
    public async Task<ActionResult<List<CourtCaseResponse>>> Get(CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId)) return Unauthorized();

        var courtCases = await courtCaseService.ListAsync(ownerId, cancellationToken);
        return courtCases.Select(ToResponse).ToList();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CourtCaseResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId)) return Unauthorized();

        var courtCase = await courtCaseService.GetByIdAsync(ownerId, id, cancellationToken);

        return courtCase is null ? NotFound() : ToResponse(courtCase);
    }

    [HttpPut("{id:guid}/status")]
    public async Task<IActionResult> SetStatus(
        Guid id, SetCourtCaseStatusRequest request, CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId)) return Unauthorized();
        if (request.StatusId == Guid.Empty)
            return BadRequest(new { error = "A status ID is required." });

        var updated = await courtCaseService.SetStatusAsync(ownerId, id, request.StatusId, cancellationToken);
        return updated ? NoContent() : NotFound();
    }

    [HttpGet("{id:guid}/documents")]
    public async Task<ActionResult<List<DocumentResponse>>> GetDocuments(Guid id, CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId)) return Unauthorized();

        var documents = await courtCaseService.ListDocumentsAsync(
            ownerId, id, cancellationToken);

        if (documents is null)
            return NotFound();

        return documents.Select(document => new DocumentResponse
        {
            Id = document.Id,
            CaseId = document.CaseId,
            Note = document.Note,
            ArchiveUploadId = document.ArchiveUploadId,
            OriginalFileName = document.OriginalFileName,
            ContentType = document.ContentType,
            SizeBytes = document.SizeBytes,
            Sha256 = document.Sha256,
            UploadedAt = document.UploadedAt
        }).ToList();
    }

    [HttpPut("{id:guid}/documents/{documentId:guid}")]
    public async Task<IActionResult> AttachDocument(
        Guid id, Guid documentId, CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId))
            return Unauthorized();

        var result = await courtCaseService.AttachDocumentAsync(
            ownerId, id, documentId, cancellationToken);

        return result switch
        {
            AttachDocumentResult.Attached => NoContent(),
            AttachDocumentResult.AlreadyAttachedToAnotherCase =>
                Conflict(new { error = "Document is already attached to another case." }),
            _ => NotFound()
        };
    }

    [HttpDelete("{id:guid}/documents/{documentId:guid}")]
    public async Task<IActionResult> DetachDocument(
        Guid id, Guid documentId, CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId))
            return Unauthorized();

        var detached = await courtCaseService.DetachDocumentAsync(
            ownerId, id, documentId, cancellationToken);

        return detached ? NoContent() : NotFound();
    }

    private static CourtCaseResponse ToResponse(CourtCaseSummary item) =>
        new(item.Id, item.Title, item.CreatedAt, new CourtCaseStatusResponse(item.StatusId, item.StatusName));
}
