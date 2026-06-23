namespace UserService.Interfaces.Repository;

public interface IIdempotencyKeyRepository
{
    public Task<bool> IsDuplicateRequest(Guid key, CancellationToken ct = default);
}