using Microsoft.EntityFrameworkCore;

namespace MyKids.Api.Infrastructure.Data;

public static class ConcurrencyRetry
{
    private const int MaxAttempts = 5;

    /// <summary>
    /// Runs <paramref name="operation"/> (load, change, save) and repeats it on fresh data when
    /// another request changed the same rows first (optimistic concurrency conflict).
    /// After the last attempt the conflict is rethrown and returned to the client as 409.
    /// </summary>
    public static async Task<T> RetryOnConflictAsync<T>(
        this AppDbContext db,
        Func<Task<T>> operation,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await operation();
            }
            catch (DbUpdateConcurrencyException) when (attempt < MaxAttempts)
            {
                db.ChangeTracker.Clear();
                // A short random pause so requests that collided don't retry in lockstep.
                await Task.Delay(Random.Shared.Next(10, 50) * attempt, cancellationToken);
            }
        }
    }
}
