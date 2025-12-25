using RivaAssessment.Repositories;

namespace RivaAssessment.Services;

/// <summary>
/// Credit refill service implementation.
/// </summary>
public class CreditRefillService : ICreditRefillService
{
    private const int MinimumCredits = 5;
    private const int MaximumCredits = 100; // optional safeguard

    private readonly ILegacyBillingRepository _billingRepository;
    private readonly ILogger<CreditRefillService> _logger;

    // Prevent concurrent refill executions
    private static readonly SemaphoreSlim _refillLock = new(1, 1);

    private static readonly string[] Users =
    {
        "user1",
        "user2",
        "user3",
        "user4"
    };

    public CreditRefillService(
        ILegacyBillingRepository billingRepository,
        ILogger<CreditRefillService> logger)
    {
        _billingRepository = billingRepository;
        _logger = logger;
    }

    public async Task RefillCreditsForAllUsersAsync()
    {
        await _refillLock.WaitAsync();
        try
        {
            foreach (var userId in Users)
            {
                var currentCredits = await _billingRepository.GetCreditsAsync(userId);

                if (currentCredits < MinimumCredits)
                {
                    var refillAmount = Math.Min(MinimumCredits, MaximumCredits);

                    await _billingRepository.SetCreditsAsync(userId, refillAmount);

                    _logger.LogInformation(
                        "Credits refilled for user {UserId}. New balance: {Credits}",
                        userId,
                        refillAmount);
                }
            }
        }
        finally
        {
            _refillLock.Release();
        }
    }
}
