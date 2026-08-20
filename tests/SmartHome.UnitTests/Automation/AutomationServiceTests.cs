using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using SmartHome.Application.DTOs;
using SmartHome.Application.Interfaces;
using SmartHome.Domain.Entities;
using SmartHome.Domain.Enums;
using SmartHome.Infrastructure.Services;

namespace SmartHome.UnitTests.Automation;

[TestFixture]
public class AutomationServiceTests
{
    private Mock<IIntelligenceRepository> _mockIntelligenceRepo = null!;
    private Mock<IApplianceRepository> _mockApplianceRepo = null!;
    private Mock<IRealtimeNotifier> _mockNotifier = null!;
    private Mock<ICurrentUserContext> _mockUserContext = null!;
    private Mock<ILogger<AutomationService>> _mockLogger = null!;
    private AutomationService _service = null!;

    [SetUp]
    public void Setup()
    {
        _mockIntelligenceRepo = new Mock<IIntelligenceRepository>();
        _mockApplianceRepo = new Mock<IApplianceRepository>();
        _mockNotifier = new Mock<IRealtimeNotifier>();
        _mockUserContext = new Mock<ICurrentUserContext>();
        _mockLogger = new Mock<ILogger<AutomationService>>();

        _mockUserContext.Setup(c => c.TenantId).Returns(1);

        _service = new AutomationService(
            _mockIntelligenceRepo.Object,
            _mockApplianceRepo.Object,
            _mockNotifier.Object,
            _mockLogger.Object,
            _mockUserContext.Object);
    }

    [Test]
    public async Task CreateRuleAsync_WithValidDto_ShouldAddAndReturnRuleDto()
    {
        // Arrange
        var dto = new CreateAutomationRuleDto("Overload Protection", 5, 2400, "TurnOff");
        _mockIntelligenceRepo.Setup(r => r.AddAutomationRuleAsync(It.IsAny<AutomationRule>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _service.CreateRuleAsync(dto);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be("Overload Protection");
        result.ThresholdWatts.Should().Be(2400);
        result.ActionType.Should().Be("TurnOff");
        result.IsEnabled.Should().BeTrue();
    }

    [Test]
    public async Task EvaluateRulesAsync_WhenWattsExceedThreshold_ShouldTriggerAutoTurnOff()
    {
        // Arrange: Enabled rule for Appliance 5 with 2000W cutoff
        var rule = new AutomationRule("Overload Safety", 5, 2000, RuleActionType.TurnOff, tenantId: 1, isEnabled: true) { Id = 1 };
        _mockIntelligenceRepo.Setup(r => r.GetAutomationRulesAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<AutomationRule> { rule });

        var appliance = new Appliance("Induction Stove", "Kitchen", true, 2200, tenantId: 1) { Id = 5 };
        _mockApplianceRepo.Setup(r => r.GetByIdAsync(5, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appliance);

        var telemetry = new DeviceTelemetryDto(5, "Induction Stove", "Kitchen", 2350, 230.0, 10.2, true, DateTime.UtcNow);

        // Act
        await _service.EvaluateRulesAsync(telemetry);

        // Assert: Verify ToggleAsync was called to turn off device
        _mockApplianceRepo.Verify(r => r.ToggleAsync(5, 1, It.IsAny<CancellationToken>()), Times.Once);
        _mockNotifier.Verify(n => n.NotifyApplianceToggledAsync(It.IsAny<ApplianceDto>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
