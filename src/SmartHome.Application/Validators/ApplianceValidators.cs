using FluentValidation;
using SmartHome.Application.DTOs;

namespace SmartHome.Application.Validators;

public class CreateApplianceValidator : AbstractValidator<CreateApplianceDto>
{
    public CreateApplianceValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Appliance name is required.")
            .MinimumLength(2).WithMessage("Appliance name must be at least 2 characters.")
            .MaximumLength(150).WithMessage("Appliance name cannot exceed 150 characters.");

        RuleFor(x => x.Room)
            .NotEmpty().WithMessage("Room is required.")
            .MinimumLength(2).WithMessage("Room name must be at least 2 characters.")
            .MaximumLength(100).WithMessage("Room name cannot exceed 100 characters.");

        RuleFor(x => x.PowerWatts)
            .InclusiveBetween(1, 10000)
            .WithMessage("Power consumption must be between 1 and 10,000 Watts.");
    }
}

public class UpdateApplianceValidator : AbstractValidator<UpdateApplianceDto>
{
    public UpdateApplianceValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("Valid appliance ID is required.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Appliance name is required.")
            .MinimumLength(2).WithMessage("Appliance name must be at least 2 characters.")
            .MaximumLength(150).WithMessage("Appliance name cannot exceed 150 characters.");

        RuleFor(x => x.Room)
            .NotEmpty().WithMessage("Room is required.")
            .MinimumLength(2).WithMessage("Room name must be at least 2 characters.")
            .MaximumLength(100).WithMessage("Room name cannot exceed 100 characters.");

        RuleFor(x => x.PowerWatts)
            .InclusiveBetween(1, 10000)
            .WithMessage("Power consumption must be between 1 and 10,000 Watts.");
    }
}
