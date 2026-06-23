using StackExchange.Redis;
using UserService.AppSettings;
using UserService.Interfaces.Repository;

namespace UserService.Repository;

public class IdempotencyKeyRepository : IIdempotencyKeyRepository
{
    private readonly IDatabase _idempotencyDb;
    
    public IdempotencyKeyRepository(IConnectionMultiplexer connectionMultiplexer)
    {
        _idempotencyDb = connectionMultiplexer.GetDatabase();
    }
    
    public async Task<bool> IsDuplicateRequest(Guid key, CancellationToken ct = default)
    {
        var wasAdded = await _idempotencyDb.StringSetAsync(
            key: new RedisKey(key.ToString()),
            value: "1",
            expiry: TimeSpan.FromHours(24),
            when: When.NotExists
        );
        return !wasAdded;
    }
}