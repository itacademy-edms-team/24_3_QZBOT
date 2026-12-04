using System.Security.Cryptography;
using Backend.Models;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Documents;

public enum DeleteDocumentResult { Deleted, NotFound, StorageError }

public sealed class DocumentService(
    IDocumentStore store, IFileStorageService storage, DocumentFormatValidator formats,
    ILogger<DocumentService> logger)
{
    public async Task<(Stream Stream, string ContentType, string FileName)?> OpenDownloadAsync(
        string ownerId, Guid id, CancellationToken cancellationToken)
    {
        var document = await store.FindAsync(ownerId, id, cancellationToken);
        if (document is null) return null;
        try
        {
            return (storage.OpenRead(document.StorageKey), document.ContentType, document.OriginalFileName);
        }
        catch (FileNotFoundException)
        {
            logger.LogError("Stored file missing for document {DocumentId}", id);
            return null;
        }
    }

    public async Task<DeleteDocumentResult> DeleteAsync(string ownerId, Guid id, CancellationToken cancellationToken)
    {
        var document = await store.FindAsync(ownerId, id, cancellationToken);
        if (document is null) return DeleteDocumentResult.NotFound;
        try
        {
            // Keep the row when file deletion fails; a retry can finish the operation.
            // Missing files are tolerated by the storage implementation.
            await storage.DeleteAsync(document.StorageKey, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogError(exception, "Could not remove stored file for document {DocumentId}", id);
            return DeleteDocumentResult.StorageError;
        }
        await store.RemoveAsync(document, cancellationToken);
        return DeleteDocumentResult.Deleted;
    }

    public async Task<(DocumentMetadata? Document, string? Error)> UploadAsync(
        string ownerId, string fileName, long length, Stream input, string? note,
        CancellationToken cancellationToken)
    {
        if (length <= 0)
            return (null, "Select a non-empty PDF, DOCX, JPEG, PNG, MP3, WAV or M4A file.");

        var originalName = DocumentFormatValidator.FileName(fileName);
        if (string.IsNullOrWhiteSpace(originalName) || originalName.Length > 255)
            return (null, "Invalid file name.");

        var extension = Path.GetExtension(originalName).ToLowerInvariant();
        if (!formats.IsAllowed(extension))
            return (null, "Only PDF, DOCX, JPEG, PNG, MP3, WAV and M4A files are supported.");

        var maxFileBytes = formats.MaxBytes(extension);
        if (length > maxFileBytes)
            return (null, $"File exceeds the {maxFileBytes / 1024 / 1024} MB limit.");

        using var buffer = new MemoryStream((int)length);
        await input.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length != length || buffer.Length > maxFileBytes || !formats.HasExpectedFormat(buffer, extension))
            return (null, "File content does not match its extension.");

        return (await SaveAsync(ownerId, originalName, extension, buffer, cancellationToken, note?.Trim()), null);
    }

    internal async Task<DocumentMetadata> SaveAsync(
        string ownerId, string originalName, string extension, MemoryStream buffer,
        CancellationToken cancellationToken, string? note = null, ArchiveUpload? archiveUpload = null)
    {
        var document = new Document
        {
            OwnerId = ownerId,
            Note = note,
            ArchiveUpload = archiveUpload,
            OriginalFileName = originalName,
            ContentType = formats.ContentType(extension),
            SizeBytes = buffer.Length,
            Sha256 = Convert.ToHexString(SHA256.HashData(buffer.GetBuffer().AsSpan(0, (int)buffer.Length)))
                .ToLowerInvariant(),
            StorageKey = string.Empty
        };

        buffer.Position = 0;
        document.StorageKey = await storage.SaveAsync(buffer, cancellationToken);
        try
        {
            await store.AddAsync(document, cancellationToken);
        }
        catch
        {
            await storage.DeleteAsync(document.StorageKey, CancellationToken.None);
            throw;
        }

        return new DocumentMetadata
        {
            Id = document.Id,
            Note = document.Note ?? archiveUpload?.Note,
            ArchiveUploadId = document.ArchiveUploadId,
            CaseId = document.CaseId,
            OriginalFileName = document.OriginalFileName,
            ContentType = document.ContentType,
            SizeBytes = document.SizeBytes,
            Sha256 = document.Sha256,
            UploadedAt = document.UploadedAt
        };
    }
}
