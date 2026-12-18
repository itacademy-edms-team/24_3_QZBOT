using Backend.Models;

namespace Backend.Application.Documents;

public interface IDocumentStore
{
    Task<List<DocumentMetadata>> ListAsync(
        string ownerId, CancellationToken cancel);

    Task<DocumentMetadata?> GetAsync(
        string ownerId, Guid id, CancellationToken cancel);

    Task<Document?> FindAsync(string ownerId, Guid id, CancellationToken cancel);
    Task AddAsync(Document document, CancellationToken cancel);
    Task RemoveAsync(Document document, CancellationToken cancel);
}
