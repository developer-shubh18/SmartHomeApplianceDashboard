using FluentAssertions;
using NUnit.Framework;
using SmartHome.Application.DTOs;
using SmartHome.Application.Validators;

namespace SmartHome.UnitTests.Validators;

[TestFixture]
public class ApplianceValidatorTests
{
    private CreateApplianceValidator _createValidator = null!;
    private UpdateApplianceValidator _updateValidator = null!;

    [SetUp]
    public void Setup()
    {
        _createValidator = new CreateApplianceValidator();
        _updateValidator = new UpdateApplianceValidator();
    }

    [Test]
    public async Task CreateApplianceValidator_WithValidData_ShouldPassValidation()
    {
        // Arrange
        var dto = new CreateApplianceDto("Smart TV", "Living Room", true, 120);

        // Act
        var result = await _createValidator.ValidateAsync(dto);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [TestCase("", "Living Room", 100, "Appliance name is required.")]
    [TestCase("A", "Living Room", 100, "Appliance name must be at least 2 characters.")]
    [TestCase("Smart Lamp", "", 50, "Room is required.")]
    [TestCase("Smart Lamp", "Living Room", 0, "Power consumption must be between 1 and 10,000 Watts.")]
    [TestCase("Smart Lamp", "Living Room", 10001, "Power consumption must be between 1 and 10,000 Watts.")]
    public async Task CreateApplianceValidator_WithInvalidData_ShouldFailValidation(
        string name, string room, int watts, string expectedError)
    {
        // Arrange
        var dto = new CreateApplianceDto(name, room, true, watts);

        // Act
        var result = await _createValidator.ValidateAsync(dto);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage == expectedError);
    }

    [Test]
    public async Task UpdateApplianceValidator_WithValidData_ShouldPassValidation()
    {
        // Arrange
        var dto = new UpdateApplianceDto(1, "Smart Refrigerator", "Kitchen", true, 200);

        // Act
        var result = await _updateValidator.ValidateAsync(dto);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [TestCase(0, "Refrigerator", "Kitchen", 200, "Valid appliance ID is required.")]
    [TestCase(-1, "Refrigerator", "Kitchen", 200, "Valid appliance ID is required.")]
    public async Task UpdateApplianceValidator_WithInvalidId_ShouldFailValidation(
        int id, string name, string room, int watts, string expectedError)
    {
        // Arrange
        var dto = new UpdateApplianceDto(id, name, room, true, watts);

        // Act
        var result = await _updateValidator.ValidateAsync(dto);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage == expectedError);
    }
}
