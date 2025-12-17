namespace RivaAssessment.Services;

/// <summary>
/// Service for managing credit refills to ensure all users have at least 5 credits every hour.
/// This service should be implemented as a background service or scheduled job.
/// </summary>
public interface ICreditRefillService
{
    /// <summary>
    /// Refills credits for all users, ensuring each user has at least 5 credits.
    /// This method should be called regularly (e.g., every hour) to maintain minimum credit levels.
    /// </summary>
    /// <returns>A task representing the async operation</returns>
    Task RefillCreditsForAllUsersAsync();
}

