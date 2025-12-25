namespace RivaAssessment.Services;

public class CreditRefillBackgroundService : BackgroundService
{
    private readonly ICreditRefillService _refillService;
    private readonly ILogger<CreditRefillBackgroundService> _logger;

    public CreditRefillBackgroundService(
        ICreditRefillService refillService,
        ILogger<CreditRefillBackgroundService> logger)
    {
        _refillService = refillService;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Credit refill background service started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await _refillService.RefillCreditsForAllUsersAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during credit refill.");
            }

            // Run every hour
            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }
}
