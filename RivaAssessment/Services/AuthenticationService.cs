using System.Collections.Concurrent;

namespace RivaAssessment.Services;

/// <summary>
/// Authentication service implementation.
/// </summary>
public class AuthenticationService : IAuthenticationService
{
    private readonly ILogger<AuthenticationService> _logger;

    // userId -> last activity timestamp (UTC)
    private static readonly ConcurrentDictionary<string, DateTime> _userSessions = new();

    // Configurable session timeout (default: 30 minutes)
    private readonly TimeSpan _sessionTimeout;

    public AuthenticationService(
        ILogger<AuthenticationService> logger,
        TimeSpan? sessionTimeout = null)
    {
        _logger = logger;
        _sessionTimeout = sessionTimeout ?? TimeSpan.FromMinutes(30);
    }

    public Task AuthenticateAsync(string userId)
    {
        var now = DateTime.UtcNow;

        if (_userSessions.TryGetValue(userId, out var lastActivity))
        {
            if (now - lastActivity > _sessionTimeout)
            {
                _userSessions.TryRemove(userId, out _);

                _logger.LogWarning(
                    "Authentication session expired for user {UserId}", userId);

                throw new UnauthorizedAccessException("Session expired");
            }
        }

        // Sliding expiration: update activity timestamp
        _userSessions[userId] = now;

        return Task.CompletedTask;
    }
}
