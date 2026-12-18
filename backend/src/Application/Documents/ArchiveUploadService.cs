using System.IO.Compression;
using Backend.Models;

namespace Backend.Application.Documents;

public sealed class ArchiveUploadService(DocumentService documents, DocumentFormatValidator formats)
{
    private const int MaxArchiveEntries = 20;
    private const long MaxExpandedBytes = 100L * 1024 * 1024;

    public async Task<(ArchiveUploadResult? Result, string? Error)> UploadAsync(
        string ownerId, string fileName, long length, Stream source, string? note, CancellationToken cancel)
    {
        if (length is <= 0 or > DocumentFormatValidator.MaxAudioBytes ||
            !string.Equals(Path.GetExtension(fileName), ".zip", StringComparison.OrdinalIgnoreCase))
            return (null, "Select a ZIP archive up to 25 MB.");

        using var archiveBuffer = new MemoryStream((int)length);
        await source.CopyToAsync(archiveBuffer, cancel);
        if (archiveBuffer.Length != length || archiveBuffer.Length > DocumentFormatValidator.MaxAudioBytes)
            return (null, "Invalid archive size.");

        try
        {
            archiveBuffer.Position = 0;
            using var archive = new ZipArchive(archiveBuffer, ZipArchiveMode.Read, leaveOpen: true);
            if (archive.Entries.Count is < 1 or > MaxArchiveEntries)
                return (null, "ZIP must contain 1 to 20 entries.");
            return (await ProcessEntriesAsync(ownerId, archive, note?.Trim(), cancel), null);
        }
        catch (InvalidDataException)
        {
            return (null, "Invalid ZIP archive.");
        }
    }

    private async Task<ArchiveUploadResult> ProcessEntriesAsync(
        string ownerId, ZipArchive archive, string? note, CancellationToken cancel)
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
                using var content = await ReadEntryAsync(entry, cancel);
                var extension = Path.GetExtension(entry.FullName).ToLowerInvariant();
                if (content.Length != entry.Length || !formats.HasExpectedFormat(content, extension))
                    throw new InvalidDataException("File content does not match its extension.");
                expandedBytes += content.Length;
                result.Uploaded.Add(await documents.SaveAsync(
                    ownerId, entry.FullName, extension, content, cancel, archiveUpload: upload));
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

    private static async Task<MemoryStream> ReadEntryAsync(ZipArchiveEntry entry, CancellationToken cancel)
    {
        // CheckEntry has validated the declared size against both limits.
        // A stream backed by an array cannot grow beyond that size.
        var buffer = new byte[(int)entry.Length];
        var content = new MemoryStream(buffer, 0, buffer.Length, writable: true, publiclyVisible: true);
        content.SetLength(0);
        try
        {
            await using var entryStream = entry.Open();
            await entryStream.CopyToAsync(content, cancel);
            return content;
        }
        catch (NotSupportedException exception)
        {
            content.Dispose();
            throw new InvalidDataException("Expanded size limit exceeded.", exception);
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
