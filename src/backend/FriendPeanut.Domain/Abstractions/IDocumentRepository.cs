using FriendPeanut.Domain.Inventory;
namespace FriendPeanut.Domain.Abstractions;
public interface IDocumentRepository : IRepository<Document> {
    Task<bool> IsDocumentNoUniqueAsync(string documentNo, CancellationToken cancellationToken = default);
}
