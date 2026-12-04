using System.ComponentModel.DataAnnotations;
using Backend.Models;
using System.Security.Claims;
using Backend.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Backend.Application.Documents;

namespace Backend.Controllers;

[ApiController]
[Authorize]
[Route("api/documents")]
public sealed class DocumentsController(
    DocumentService documents,
    ArchiveUploadService archives,
    DocumentQueryService documentQueries) : ControllerBase
{
    private const int MaxRequestBytes = 27 * 1024 * 1024;

    [HttpGet]
    public async Task<ActionResult<List<DocumentResponse>>> List(
        CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId))
            return Unauthorized();

        var items = await documentQueries.ListAsync(ownerId, cancellationToken);

        return items.Select(ToResponse).ToList();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DocumentResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId)) return Unauthorized();

        var document = await documentQueries.GetAsync(ownerId, id, cancellationToken);
        return document is null ? NotFound() : ToResponse(document);
    }

    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId)) return Unauthorized();
        var download = await documents.OpenDownloadAsync(ownerId, id, cancellationToken);
        return download is null ? NotFound() : File(download.Value.Stream, download.Value.ContentType, download.Value.FileName);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId)) return Unauthorized();
        return await documents.DeleteAsync(ownerId, id, cancellationToken) switch
        {
            DeleteDocumentResult.NotFound => NotFound(),
            DeleteDocumentResult.StorageError => Problem("Could not remove the stored file. Please retry.",
                statusCode: StatusCodes.Status500InternalServerError),
            _ => NoContent()
        };
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<IActionResult> Upload([FromForm] IFormFile? file,
        [FromForm, StringLength(Document.MaxNoteLength)] string? note, CancellationToken cancellationToken)
    {
        if (file is null || file.Length <= 0)
            return BadRequest(new { error = "Select a non-empty PDF, DOCX, JPEG, PNG, MP3, WAV or M4A file." });

        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId)) return Unauthorized();

        await using var input = file.OpenReadStream();
        var (document, error) = await documents.UploadAsync(
            ownerId, file.FileName, file.Length, input, note, cancellationToken);
        return document is null
            ? BadRequest(new { error })
            : StatusCode(StatusCodes.Status201Created, ToResponse(document));
    }

    [HttpPost("archive")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<IActionResult> UploadArchive([FromForm] IFormFile? file,
        [FromForm, StringLength(Document.MaxNoteLength)] string? note, CancellationToken cancellationToken)
    {
        if (file is null)
            return BadRequest(new { error = "Select a ZIP archive up to 25 MB." });

        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(ownerId)) return Unauthorized();

        await using var input = file.OpenReadStream();
        var (result, error) = await archives.UploadAsync(
            ownerId, file.FileName, file.Length, input, note, cancellationToken);
        if (result is null) return BadRequest(new { error });

        return Ok(new ArchiveUploadResponse
        {
            Uploaded = result.Uploaded.Select(ToResponse).ToList(),
            Rejected = result.Rejected.Select(item => new RejectedArchiveFile
            {
                FileName = item.FileName,
                Reason = item.Reason
            }).ToList()
        });
    }

    private static DocumentResponse ToResponse(DocumentMetadata document) =>
        new DocumentResponse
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
        };
}
