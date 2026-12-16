using System.Security.Claims;
using Backend.Contracts;
using Backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Backend.Application.Cases;

namespace Backend.Controllers;

[ApiController]
[Authorize]
[Route(BaseRoute)]
public sealed class CasesController(ICourtCaseRepository repository) : ControllerBase
{
    private const string BaseRoute = "api/cases";

    [HttpPost]
    public async Task<ActionResult<CourtCaseResponse>> Create(
        CreateCourtCaseRequest request,
        CancellationToken cancel)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId)) return Unauthorized();

        var courtCase = new CourtCase(ownerId, request.Title);
        await repository.AddAsync(courtCase, cancel);

        var response = new CourtCaseResponse(courtCase.Id, courtCase.Title, courtCase.CreatedAt,
            new CourtCaseStatusResponse(courtCase.StatusId, CourtCaseStatus.InProgressName));
        return Created($"/{BaseRoute}/{courtCase.Id}", response);
    }

    [HttpGet]
    public async Task<ActionResult<List<CourtCaseResponse>>> Get(CancellationToken cancel)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId)) return Unauthorized();

        var courtCases = await repository.ListAsync(ownerId, cancel);
        return courtCases.Select(ToResponse).ToList();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CourtCaseResponse>> GetById(Guid id, CancellationToken cancel)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId)) return Unauthorized();

        var courtCase = await repository.GetByIdAsync(ownerId, id, cancel);

        return courtCase is null ? NotFound() : ToResponse(courtCase);
    }

    [HttpPut("{id:guid}/status")]
    public async Task<IActionResult> SetStatus(
        Guid id, SetCourtCaseStatusRequest request, CancellationToken cancel)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId)) return Unauthorized();
        if (request.StatusId == Guid.Empty)
            return BadRequest(new { error = "A status ID is required." });

        var updated = await repository.SetStatusAsync(ownerId, id, request.StatusId, cancel);
        return updated ? NoContent() : NotFound();
    }

    [HttpGet("{id:guid}/documents")]
    public async Task<ActionResult<List<DocumentResponse>>> GetDocuments(Guid id, CancellationToken cancel)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId)) return Unauthorized();

        var documents = await repository.ListDocumentsAsync(
            ownerId, id, cancel);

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
        Guid id, Guid documentId, CancellationToken cancel)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId))
            return Unauthorized();

        var result = await repository.AttachDocumentAsync(
            ownerId, id, documentId, cancel);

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
        Guid id, Guid documentId, CancellationToken cancel)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId))
            return Unauthorized();

        var detached = await repository.DetachDocumentAsync(
            ownerId, id, documentId, cancel);

        return detached ? NoContent() : NotFound();
    }

    private static CourtCaseResponse ToResponse(CourtCaseSummary item) =>
        new(item.Id, item.Title, item.CreatedAt, new CourtCaseStatusResponse(item.StatusId, item.StatusName));
}
