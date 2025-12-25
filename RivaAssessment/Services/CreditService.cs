using System.Collections.Concurrent;
using RivaAssessment.Repositories;

namespace RivaAssessment.Services;

public class CreditService : ICreditService
{
    private readonly ILegacyBillingRepository _billingRepository;
    private readonly ILogger<CreditService> _logger;

    // In-memory credit cache
    private static readonly ConcurrentDictionary<string, int> _creditCache = new();

    // Per-user locks to avoid race conditions
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();

    public CreditService(
        ILegacyBillingRepository billingRepository,
        ILogger<CreditService> logger)
    {
        _billingRepository = billingRepository;
        _logger = logger;
    }

    public async Task<bool> TryDeductCreditAsync(string userId)
    {
        var userLock = _locks.GetOrAdd(userId, _ => new SemaphoreSlim(1, 1));

        await userLock.WaitAsync();
        try
        {
            // Load credits into cache if missing
            if (!_creditCache.TryGetValue(userId, out var credits))
            {
                credits = await _billingRepository.GetCreditsAsync(userId);
                _creditCache[userId] = credits;
            }

            // No credits =  fail fast
            if (credits <= 0)
            {
                return false;
            }

            // Deduct 1 credit atomically
            _creditCache[userId] = credits - 1;

            // Persist asynchronously (fire-and-forget style)
            _ = _billingRepository.DeductCreditsAsync(userId, 1);

            return true;
        }
        finally
        {
            userLock.Release();
        }
    }
}
