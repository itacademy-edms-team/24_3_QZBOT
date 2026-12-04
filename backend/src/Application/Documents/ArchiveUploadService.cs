using System.IO.Compression;
using Backend.Models;

namespace Backend.Application.Documents;

public sealed class ArchiveUploadService(DocumentService documents, DocumentFormatValidator formats)
{
    private const int MaxArchiveEntries = 20;
    private const long MaxExpandedBytes = 100L * 1024 * 1024;

    public async Task<(ArchiveUploadResult? Result, string? Error)> UploadAsync(
        string ownerId, string fileName, long length, Stream source, string? note, CancellationToken cancellationToken)
    {
        if (length is <= 0 or > DocumentFormatValidator.MaxAudioBytes ||
            !string.Equals(Path.GetExtension(fileName), ".zip", StringComparison.OrdinalIgnoreCase))
            return (null, "Select a ZIP archive up to 25 MB.");

        using var archiveBuffer = new MemoryStream((int)length);
        await source.CopyToAsync(archiveBuffer, cancellationToken);
        if (archiveBuffer.Length != length || archiveBuffer.Length > DocumentFormatValidator.MaxAudioBytes)
            return (null, "Invalid archive size.");

        try
        {
            archiveBuffer.Position = 0;
            using var archive = new ZipArchive(archiveBuffer, ZipArchiveMode.Read, leaveOpen: true);
            if (archive.Entries.Count is < 1 or > MaxArchiveEntries)
                return (null, "ZIP must contain 1 to 20 entries.");
            return (await ProcessEntriesAsync(ownerId, archive, note?.Trim(), cancellationToken), null);
        }
        catch (InvalidDataException)
        {
            return (null, "Invalid ZIP archive.");
        }
    }

    private async Task<ArchiveUploadResult> ProcessEntriesAsync(
        string ownerId, ZipArchive archive, string? note, CancellationToken cancellationToken)
    {
        var result = new ArchiveUploadResult();
        var upload = string.IsNullOrEmpty(note) ? null : new ArchiveUpload { Note = note };
        long expandedBytes = 0;
        foreach (var entry in archive.Entries)
        {
            var rejection = CheckEntry(entry, expandedBytes);
            if (rejection is not null)
            {
                Reject(result, entry.FullName, rejection);
                continue;
            }

            try
            {
                using var content = await ReadEntryAsync(entry, expandedBytes, cancellationToken);
                var extension = Path.GetExtension(entry.FullName).ToLowerInvariant();
                if (content.Length != entry.Length || !formats.HasExpectedFormat(content, extension))
                    throw new InvalidDataException("File content does not match its extension.");
                expandedBytes += content.Length;
                result.Uploaded.Add(await documents.SaveAsync(
                    ownerId, entry.FullName, extension, content, cancellationToken, archiveUpload: upload));
            }
            catch (InvalidDataException exception)
            {
                Reject(result, entry.FullName, exception.Message);
            }
        }
        return result;
    }

    private string? CheckEntry(ZipArchiveEntry entry, long expandedBytes)
    {
        var name = entry.FullName;
        if (name.Length > 255 || name.Contains('/') || name.Contains('\\') ||
            name.Contains(':') || name is "." or ".." || string.IsNullOrWhiteSpace(name))
            return "Nested or unsafe path.";
        if (!formats.IsAllowedInArchive(Path.GetExtension(name).ToLowerInvariant()))
            return "Only PDF and DOCX are allowed in ZIP.";
        if (entry.Length is <= 0 or > DocumentFormatValidator.MaxDocumentBytes ||
            expandedBytes + entry.Length > MaxExpandedBytes)
            return "Expanded size limit exceeded.";
        return null;
    }

    private static async Task<MemoryStream> ReadEntryAsync(
        ZipArchiveEntry entry, long expandedBytes, CancellationToken cancellationToken)
    {
        var content = new MemoryStream((int)entry.Length);
        try
        {
            await using var entryStream = entry.Open();
            var chunk = new byte[81920];
            int read;
            while ((read = await entryStream.ReadAsync(chunk, cancellationToken)) > 0)
            {
                if (content.Length + read > DocumentFormatValidator.MaxDocumentBytes ||
                    expandedBytes + content.Length + read > MaxExpandedBytes)
                    throw new InvalidDataException("Expanded size limit exceeded.");
                await content.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
            }
            return content;
        }
        catch
        {
            content.Dispose();
            throw;
        }
    }

    private static void Reject(ArchiveUploadResult result, string name, string reason) =>
        result.Rejected.Add(new ArchiveRejection(name, reason));
}
