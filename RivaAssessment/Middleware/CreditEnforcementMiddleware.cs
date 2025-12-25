using RivaAssessment.Services;

namespace RivaAssessment.Middleware;

public class CreditEnforcementMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<CreditEnforcementMiddleware> _logger;

    public CreditEnforcementMiddleware(
        RequestDelegate next,
        ILogger<CreditEnforcementMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context,
        ICreditService creditService,
        IAuthenticationService authenticationService)
    {
        if (!context.Request.Headers.TryGetValue("X-User-Id", out var userIdValues))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsync("Missing X-User-Id header");
            return;
        }

        var userId = userIdValues.ToString();

        try
        {
            await authenticationService.AuthenticateAsync(userId);
        }
        catch (UnauthorizedAccessException)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Session expired");
            return;
        }

        var success = await creditService.TryDeductCreditAsync(userId);

        if (!success)
        {
            context.Response.StatusCode = StatusCodes.Status402PaymentRequired;
            await context.Response.WriteAsync("Insufficient credits");
            return;
        }

        await _next(context);
    }
}
