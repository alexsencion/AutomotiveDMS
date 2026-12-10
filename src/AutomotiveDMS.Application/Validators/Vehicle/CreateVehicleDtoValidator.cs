using AutomotiveDMS.Application.DTOs.Vehicle;
using AutomotiveDMS.Domain.Enums;
using AutomotiveDMS.Domain.ValueObjects;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace AutomotiveDMS.Application.Validators.Vehicle
{
    public class CreateVehicleDtoValidator : AbstractValidator<CreateVehicleDto>
    {
        public const int MinYear = 1980;
        public const int MaxMileage = 2_000_000;
        public const decimal MaxPrice = 100_000_000m;

        public static readonly IReadOnlyList<VehicleStatus> AllowedInitialStatuses =
            [VehicleStatus.Available, VehicleStatus.InTransit, VehicleStatus.InRepair];

        public CreateVehicleDtoValidator(TimeProvider timeProvider)
        {
            RuleLevelCascadeMode = CascadeMode.Stop;

            var maxYear = timeProvider.GetUtcNow().Year + 1;

            RuleFor(x => x.Vin)
                .NotEmpty()
                .WithMessage("VIN is required.")
                .Custom((vin, context) =>
                {
                    if (!Vin.TryCreate(vin, out _, out var error))
                        context.AddFailure(error);
                });

            RuleFor(x => x.Make)
                .NotEmpty().WithMessage("Make is required.")
                .MaximumLength(100);

            RuleFor(x => x.Model)
                .NotEmpty().WithMessage("Model is required.")
                .MaximumLength(100);

            RuleFor(x => x.Year)
                .NotNull().WithMessage("Year is required.")
                .InclusiveBetween(MinYear, maxYear).WithMessage($"Year must be between {MinYear} and {maxYear}.");

            RuleFor(x => x.Color).MaximumLength(50);
            RuleFor(x => x.Trim).MaximumLength(100);

            RuleFor(x => x.Mileage)
                .InclusiveBetween(0, MaxMileage)
                .When(x => x.Mileage.HasValue)
                .WithMessage(FormattableString.Invariant($"Mileage must be between 0 and {MaxMileage:N0} km."));

            RuleFor(x => x.PurchasePrice)
                .NotNull().WithMessage("Purchase price is required.")
                .GreaterThan(0).WithMessage("Purchase price must be greater than zero.")
                .LessThanOrEqualTo(MaxPrice).WithMessage(FormattableString.Invariant($"Purchase price cannot exceed RD${MaxPrice:N0}."))
                .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("Purchase price can have at most 2 decimal places.");

            RuleFor(x => x.ListPrice)
                .NotNull().WithMessage("List price is required.")
                .GreaterThan(0).WithMessage("List price must be greater than zero.")
                .LessThanOrEqualTo(MaxPrice).WithMessage(FormattableString.Invariant($"List price cannot exceed RD${MaxPrice:N0}."))
                .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("List price can have at most 2 decimal places.");

            RuleFor(x => x.ZoneId)
                .NotNull().WithMessage("Select a zone.")
                .GreaterThan(0).WithMessage("Select a zone.");

            RuleFor(x => x.InitialStatus)
                .Must(s => AllowedInitialStatuses.Contains(s))
                .WithMessage("A new vehicle must start as Available, In transit or In repair.");

            RuleFor(x => x.Notes).MaximumLength(2000);
        }
    }
}
