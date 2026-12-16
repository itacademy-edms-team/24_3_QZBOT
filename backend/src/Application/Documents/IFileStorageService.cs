namespace Backend.Application.Documents;

public interface IFileStorageService
{
    Task<string> SaveAsync(Stream source, CancellationToken cancel = default);

    Stream OpenRead(string storageKey);

    Task DeleteAsync(string storageKey, CancellationToken cancel = default);
}
