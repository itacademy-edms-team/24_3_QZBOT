namespace Backend.Application.Documents;

public sealed class DocumentQueryService(IDocumentStore store)
{
    public Task<List<DocumentMetadata>> ListAsync(
        string ownerId, CancellationToken cancel) =>
        store.ListAsync(ownerId, cancel);

    public Task<DocumentMetadata?> GetAsync(
        string ownerId, Guid id, CancellationToken cancel) =>
        store.GetAsync(ownerId, id, cancel);
}