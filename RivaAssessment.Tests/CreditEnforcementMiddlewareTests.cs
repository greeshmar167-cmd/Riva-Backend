using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using RivaAssessment.Middleware;
using RivaAssessment.Services;
using Xunit;

namespace RivaAssessment.Tests;

/// <summary>
/// Tests for the Credit Enforcement Middleware
/// </summary>
public class CreditEnforcementMiddlewareTests
{
    private readonly Mock<ICreditService> _creditServiceMock;
    private readonly Mock<IAuthenticationService> _authenticationServiceMock;
    private readonly Mock<ILogger<CreditEnforcementMiddleware>> _loggerMock;
    private readonly RequestDelegate _next;

    public CreditEnforcementMiddlewareTests()
    {
        _creditServiceMock = new Mock<ICreditService>();
        _authenticationServiceMock = new Mock<IAuthenticationService>();
        _loggerMock = new Mock<ILogger<CreditEnforcementMiddleware>>();

        _next = (HttpContext context) => Task.CompletedTask;

        _authenticationServiceMock
            .Setup(a => a.AuthenticateAsync(It.IsAny<string>()))
            .Returns(Task.CompletedTask);
    }

    [Fact]
    public async Task InvokeAsync_Returns400_WhenUserIdHeaderMissing()
    {
        // Arrange
        var context = new DefaultHttpContext();

        var middleware = new CreditEnforcementMiddleware(
            _next,
            _loggerMock.Object);

        // Act
        await middleware.InvokeAsync(
            context,
            _creditServiceMock.Object,
            _authenticationServiceMock.Object);

        // Assert
        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_Returns401_WhenSessionExpired()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers["X-User-Id"] = "expired-user";

        _authenticationServiceMock
            .Setup(a => a.AuthenticateAsync("expired-user"))
            .ThrowsAsync(new UnauthorizedAccessException());

        var middleware = new CreditEnforcementMiddleware(
            _next,
            _loggerMock.Object);

        // Act
        await middleware.InvokeAsync(
            context,
            _creditServiceMock.Object,
            _authenticationServiceMock.Object);

        // Assert
        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_Returns402_WhenUserHasNoCredits()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers["X-User-Id"] = "user-no-credits";

        _creditServiceMock
            .Setup(s => s.TryDeductCreditAsync("user-no-credits"))
            .ReturnsAsync(false);

        var middleware = new CreditEnforcementMiddleware(
            _next,
            _loggerMock.Object);

        // Act
        await middleware.InvokeAsync(
            context,
            _creditServiceMock.Object,
            _authenticationServiceMock.Object);

        // Assert
        Assert.Equal(StatusCodes.Status402PaymentRequired, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_AllowsRequest_WhenUserIsAuthenticatedAndHasCredits()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers["X-User-Id"] = "user-with-credits";

        _creditServiceMock
            .Setup(s => s.TryDeductCreditAsync("user-with-credits"))
            .ReturnsAsync(true);

        var nextCalled = false;

        RequestDelegate next = ctx =>
        {
            nextCalled = true;
            ctx.Response.StatusCode = StatusCodes.Status200OK;
            return Task.CompletedTask;
        };

        var middleware = new CreditEnforcementMiddleware(
            next,
            _loggerMock.Object);

        // Act
        await middleware.InvokeAsync(
            context,
            _creditServiceMock.Object,
            _authenticationServiceMock.Object);

        // Assert
        Assert.True(nextCalled);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
    }
}
