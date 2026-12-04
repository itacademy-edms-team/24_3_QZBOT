namespace Backend.Application.Documents;

public sealed class DocumentQueryService(IDocumentStore store)
{
    public Task<List<DocumentMetadata>> ListAsync(
        string ownerId, CancellationToken cancellationToken) =>
        store.ListAsync(ownerId, cancellationToken);

    public Task<DocumentMetadata?> GetAsync(
        string ownerId, Guid id, CancellationToken cancellationToken) =>
        store.GetAsync(ownerId, id, cancellationToken);
}