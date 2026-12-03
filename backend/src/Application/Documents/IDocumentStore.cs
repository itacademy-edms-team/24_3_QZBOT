using Backend.Models;

namespace Backend.Application.Documents;

public interface IDocumentStore
{
    Task<List<DocumentMetadata>> ListAsync(
        string ownerId, CancellationToken cancellationToken);

    Task<DocumentMetadata?> GetAsync(
        string ownerId, Guid id, CancellationToken cancellationToken);

    Task<Document?> FindAsync(string ownerId, Guid id, CancellationToken cancellationToken);
    Task AddAsync(Document document, CancellationToken cancellationToken);
    Task RemoveAsync(Document document, CancellationToken cancellationToken);
}
