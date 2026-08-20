using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using SmartHome.Application.DTOs;
using SmartHome.Application.Exceptions;
using SmartHome.Application.Interfaces;
using SmartHome.Application.Services;
using SmartHome.Application.Validators;
using SmartHome.Domain.Entities;
using SmartHome.Domain.Enums;
using ValidationException = SmartHome.Application.Exceptions.ValidationException;

namespace SmartHome.UnitTests.Services;

[TestFixture]
public class ApplianceServiceTests
{
    private Mock<IApplianceRepository> _mockRepo = null!;
    private Mock<IRealtimeNotifier> _mockNotifier = null!;
    private Mock<ICurrentUserContext> _mockUserContext = null!;
    private IValidator<CreateApplianceDto> _createValidator = null!;
    private IValidator<UpdateApplianceDto> _updateValidator = null!;
    private Mock<ILogger<ApplianceService>> _mockLogger = null!;
    private ApplianceService _service = null!;

    [SetUp]
    public void Setup()
    {
        _mockRepo = new Mock<IApplianceRepository>();
        _mockNotifier = new Mock<IRealtimeNotifier>();
        _mockUserContext = new Mock<ICurrentUserContext>();
        _mockUserContext.Setup(c => c.TenantId).Returns(1);

        _createValidator = new CreateApplianceValidator();
        _updateValidator = new UpdateApplianceValidator();
        _mockLogger = new Mock<ILogger<ApplianceService>>();

        _service = new ApplianceService(
            _mockRepo.Object,
            _createValidator,
            _updateValidator,
            _mockNotifier.Object,
            _mockLogger.Object,
            _mockUserContext.Object);
    }

    [Test]
    public async Task GetAllAsync_ShouldReturnMappedDtos()
    {
        // Arrange
        var appliances = new List<Appliance>
        {
            new("Smart TV", "Living Room", true, 120, tenantId: 1) { Id = 1 },
            new("AC", "Bedroom", false, 1500, tenantId: 1) { Id = 2 }
        };
        _mockRepo.Setup(r => r.GetAllAsync(It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(appliances);

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        result.Should().HaveCount(2);
        result[0].Name.Should().Be("Smart TV");
        result[0].Room.Should().Be("Living Room");
        result[0].IsOn.Should().BeTrue();
        result[0].PowerWatts.Should().Be(120);
    }

    [Test]
    public async Task GetByIdAsync_WhenFound_ShouldReturnDto()
    {
        // Arrange
        var appliance = new Appliance("Smart TV", "Living Room", true, 120, tenantId: 1) { Id = 1 };
        _mockRepo.Setup(r => r.GetByIdAsync(1, It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(appliance);

        // Act
        var result = await _service.GetByIdAsync(1);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(1);
        result.Name.Should().Be("Smart TV");
    }

    [Test]
    public void GetByIdAsync_WhenNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        _mockRepo.Setup(r => r.GetByIdAsync(99, It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Appliance?)null);

        // Act & Assert
        Assert.ThrowsAsync<NotFoundException>(async () => await _service.GetByIdAsync(99));
    }

    [Test]
    public async Task CreateAsync_WithValidDto_ShouldAddAndReturnDtoAndNotify()
    {
        // Arrange
        var dto = new CreateApplianceDto("Microwave", "Kitchen", false, 800);
        _mockRepo.Setup(r => r.AddAsync(It.IsAny<Appliance>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(5);
        _mockRepo.Setup(r => r.GetStatsAsync(It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DashboardStatsDto(1, 0, 0, new List<RoomPowerDto>()));

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        result.Id.Should().Be(5);
        result.Name.Should().Be("Microwave");
        result.Room.Should().Be("Kitchen");
        result.PowerWatts.Should().Be(800);

        _mockRepo.Verify(r => r.AddAsync(It.IsAny<Appliance>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockRepo.Verify(r => r.AddAuditLogAsync(It.Is<ApplianceAuditLog>(l => l.Action == AuditAction.Created), It.IsAny<CancellationToken>()), Times.Once);
        _mockNotifier.Verify(n => n.NotifyApplianceCreatedAsync(It.Is<ApplianceDto>(a => a.Id == 5), It.IsAny<CancellationToken>()), Times.Once);
        _mockNotifier.Verify(n => n.NotifyStatsChangedAsync(It.IsAny<DashboardStatsDto>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void CreateAsync_WithInvalidDto_ShouldThrowValidationException()
    {
        // Arrange
        var dto = new CreateApplianceDto("", "Kitchen", false, 800);

        // Act & Assert
        Assert.ThrowsAsync<ValidationException>(async () => await _service.CreateAsync(dto));
        _mockRepo.Verify(r => r.AddAsync(It.IsAny<Appliance>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockNotifier.Verify(n => n.NotifyApplianceCreatedAsync(It.IsAny<ApplianceDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task UpdateAsync_WhenFound_ShouldUpdateAndNotify()
    {
        // Arrange
        var existing = new Appliance("Old TV", "Living Room", false, 100, tenantId: 1) { Id = 1 };
        var dto = new UpdateApplianceDto(1, "New Smart 4K TV", "Living Room", true, 130);

        _mockRepo.Setup(r => r.GetByIdAsync(1, It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _mockRepo.Setup(r => r.GetStatsAsync(It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DashboardStatsDto(1, 1, 130, new List<RoomPowerDto>()));

        // Act
        var result = await _service.UpdateAsync(1, dto);

        // Assert
        result.Name.Should().Be("New Smart 4K TV");
        result.IsOn.Should().BeTrue();
        result.PowerWatts.Should().Be(130);

        _mockRepo.Verify(r => r.UpdateAsync(It.IsAny<Appliance>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockRepo.Verify(r => r.AddAuditLogAsync(It.Is<ApplianceAuditLog>(l => l.Action == AuditAction.Updated), It.IsAny<CancellationToken>()), Times.Once);
        _mockNotifier.Verify(n => n.NotifyApplianceUpdatedAsync(It.Is<ApplianceDto>(a => a.Id == 1), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void UpdateAsync_WhenIdMismatch_ShouldThrowValidationException()
    {
        // Arrange
        var dto = new UpdateApplianceDto(2, "TV", "Living Room", true, 100);

        // Act & Assert
        Assert.ThrowsAsync<ValidationException>(async () => await _service.UpdateAsync(1, dto));
    }

    [Test]
    public async Task DeleteAsync_WhenFound_ShouldDeleteAndNotify()
    {
        // Arrange
        var existing = new Appliance("TV", "Living Room", true, 100, tenantId: 1) { Id = 1 };
        _mockRepo.Setup(r => r.GetByIdAsync(1, It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _mockRepo.Setup(r => r.GetStatsAsync(It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DashboardStatsDto(0, 0, 0, new List<RoomPowerDto>()));

        // Act
        await _service.DeleteAsync(1);

        // Assert
        _mockRepo.Verify(r => r.DeleteAsync(1, It.IsAny<int?>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockRepo.Verify(r => r.AddAuditLogAsync(It.Is<ApplianceAuditLog>(l => l.Action == AuditAction.Deleted), It.IsAny<CancellationToken>()), Times.Once);
        _mockNotifier.Verify(n => n.NotifyApplianceDeletedAsync(1, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task ToggleAsync_WhenFound_ShouldToggleAndNotify()
    {
        // Arrange
        var existing = new Appliance("TV", "Living Room", false, 100, tenantId: 1) { Id = 1 };
        _mockRepo.Setup(r => r.GetByIdAsync(1, It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _mockRepo.Setup(r => r.GetStatsAsync(It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DashboardStatsDto(1, 1, 100, new List<RoomPowerDto>()));

        // Act
        var result = await _service.ToggleAsync(1);

        // Assert
        _mockRepo.Verify(r => r.ToggleAsync(1, It.IsAny<int?>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockRepo.Verify(r => r.AddAuditLogAsync(It.Is<ApplianceAuditLog>(l => l.Action == AuditAction.Toggled), It.IsAny<CancellationToken>()), Times.Once);
        _mockNotifier.Verify(n => n.NotifyApplianceToggledAsync(It.Is<ApplianceDto>(a => a.Id == 1), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task GetStatsAsync_ShouldReturnCalculatedDashboardStats()
    {
        // Arrange
        var expectedStats = new DashboardStatsDto(
            4, 2, 340,
            new List<RoomPowerDto>
            {
                new("Living Room", 140, 1, 2),
                new("Kitchen", 200, 1, 2)
            });

        _mockRepo.Setup(r => r.GetStatsAsync(It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedStats);

        // Act
        var result = await _service.GetStatsAsync();

        // Assert
        result.TotalDevices.Should().Be(4);
        result.ActiveDevices.Should().Be(2);
        result.TotalActivePowerWatts.Should().Be(340);
        result.RoomPowerBreakdown.Should().HaveCount(2);
    }
}
