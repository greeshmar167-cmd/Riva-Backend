
using Microsoft.Extensions.Logging;
using Moq;
using RivaAssessment.Repositories;
using RivaAssessment.Services;
using Xunit;

namespace RivaAssessment.Tests;

/// <summary>
/// Tests for the Credit Service
/// </summary>
public class CreditServiceTests
{
    private readonly Mock<ILegacyBillingRepository> _repositoryMock;
    private readonly Mock<ILogger<CreditService>> _loggerMock;
    private readonly CreditService _creditService;

    public CreditServiceTests()
    {
        _repositoryMock = new Mock<ILegacyBillingRepository>();
        _loggerMock = new Mock<ILogger<CreditService>>();

        _creditService = new CreditService(
            _repositoryMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task TryDeductCredit_ReturnsFalse_WhenUserHasNoCredits()
    {
        // Arrange
        var userId = "user-no-credits";

        _repositoryMock
            .Setup(r => r.GetCreditsAsync(userId))
            .ReturnsAsync(0);

        // Act
        var result = await _creditService.TryDeductCreditAsync(userId);

        // Assert
        Assert.False(result);

        _repositoryMock.Verify(
            r => r.DeductCreditsAsync(It.IsAny<string>(), It.IsAny<int>()),
            Times.Never);
    }

    [Fact]
    public async Task ConcurrentDeductions_WithOneCredit_OnlyOneSucceeds()
    {
        // Arrange
        var userId = "user-one-credit";

        _repositoryMock
            .Setup(r => r.GetCreditsAsync(userId))
            .ReturnsAsync(1);

        _repositoryMock
            .Setup(r => r.DeductCreditsAsync(userId, 1))
            .ReturnsAsync(true);
 
        var tasks = new List<Task<bool>>();

        // Act: simulate 10 parallel requests
        for (int i = 0; i < 10; i++)
        {
            tasks.Add(Task.Run(() => _creditService.TryDeductCreditAsync(userId)));
        }

        var results = await Task.WhenAll(tasks);

        // Assert   
        var successCount = results.Count(r => r);
        var failureCount = results.Count(r => !r);

        Assert.Equal(1, successCount);
        Assert.Equal(9, failureCount);

        _repositoryMock.Verify(
            r => r.DeductCreditsAsync(userId, 1),
            Times.Once);
    }
}
