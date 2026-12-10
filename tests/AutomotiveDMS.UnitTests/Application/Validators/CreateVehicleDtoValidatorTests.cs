using AutomotiveDMS.Application.DTOs.Vehicle;
using AutomotiveDMS.Application.Validators.Vehicle;
using AutomotiveDMS.Domain.Enums;
using AutomotiveDMS.UnitTests.Fixtures;
using FluentAssertions;
using FluentValidation.TestHelper;
using System;
using System.Collections.Generic;
using System.Text;

namespace AutomotiveDMS.UnitTests.Application.Validators
{
    public class CreateVehicleDtoValidatorTests
    {
        private static readonly DateTimeOffset Now = new(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);

        private static CreateVehicleDtoValidator _validator = new(new FixedTimeProvider(Now));

        public static CreateVehicleDto ValidDto() => new()
        {
            Vin = "1HGCM82633A004352",
            Make = "Toyota",
            Model = "Corolla",
            Year = 2024,
            Color = "White",
            Trim = "LE",
            Mileage = 45000,
            PurchasePrice = 950_000m,
            ListPrice = 1_150_000m,
            ZoneId = 1,
            InitialStatus = VehicleStatus.Available,
            Notes = "Clean title"
        };

        [Fact]
        public void ValidDto_PassesAllRules() =>
            _validator.TestValidate(ValidDto()).ShouldNotHaveAnyValidationErrors();

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Vin_Missing_IsRequired(string vin)
        {
            Validate(d => d.Vin = vin).ShouldHaveValidationErrorFor(x => x.Vin).WithErrorMessage("VIN is required.");
        }

        [Fact]
        public void Vin_Invalid_ReportsTheVinReason() =>
            Validate(d => d.Vin = "1HGCM82633AO04352")
                .ShouldHaveValidationErrorFor(x => x.Vin)
                .WithErrorMessage("VIN cannot contain the letters I, O or Q.");

        [Fact]
        public void Vin_LowercaseWithDashes_IsValid() =>
            Validate(d => d.Vin = "1hg-cm826-33a004352").ShouldNotHaveValidationErrorFor(x => x.Vin);

        [Fact]
        public void MakeAndModel_AreRequired()
        {
            var result = Validate(d => { d.Make = ""; d.Model = ""; });

            result.ShouldHaveValidationErrorFor(x => x.Make).WithErrorMessage("Make is required.");
            result.ShouldHaveValidationErrorFor(x => x.Model).WithErrorMessage("Model is required.");
        }

        [Fact]
        public void TextFields_RespectMaxLengths()
        {
            var result = Validate(d =>
            {
                d.Make = new string('a', 101);
                d.Model = new string('a', 101);
                d.Color = new string('a', 51);
                d.Trim = new string('a', 101);
                d.Notes = new string('a', 2001);
            });

            result.ShouldHaveValidationErrorFor(x => x.Make);
            result.ShouldHaveValidationErrorFor(x => x.Model);
            result.ShouldHaveValidationErrorFor(x => x.Color);
            result.ShouldHaveValidationErrorFor(x => x.Trim);
            result.ShouldHaveValidationErrorFor(x => x.Notes);
        }

        [Theory]
        [InlineData(1980)]
        [InlineData(2027)]
        public void Year_Boundaries_AreValid(int year) =>
            Validate(d => d.Year = year).ShouldNotHaveValidationErrorFor(x => x.Year);

        [Theory]
        [InlineData(1979)]
        [InlineData(2028)]
        public void Year_OutOfRange_IsRejected(int year) =>
            Validate(d => d.Year = year)
                .ShouldHaveValidationErrorFor(x => x.Year)
                .WithErrorMessage("Year must be between 1980 and 2027.");

        [Fact]
        public void Year_Missing_ProducesASingleRequiredMessage()
        {
            var result = Validate(d => d.Year = null);

            result.ShouldHaveValidationErrorFor(x => x.Year).WithErrorMessage("Year is required.");
            result.Errors.Where(e => e.PropertyName == nameof(CreateVehicleDto.Year))
                .Should().ContainSingle("the cascade stops at the first failing rule");
        }

        [Fact]
        public void Year_UpperLimit_FollowsTheClock()
        {
            var later = new CreateVehicleDtoValidator(new FixedTimeProvider(new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero)));
            var dto = ValidDto();
            dto.Year = 2031;

            later.TestValidate(dto).ShouldNotHaveValidationErrorFor(x => x.Year);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        [InlineData(2_000_000)]
        public void Mileage_OptionalAndInRange_IsValid(int? mileage) =>
            Validate(d => d.Mileage = mileage).ShouldNotHaveValidationErrorFor(x => x.Mileage);

        [Theory]
        [InlineData(-1)]
        [InlineData(2_000_001)]
        public void Mileage_OutOfRange_IsRejected(int mileage) =>
            Validate(d => d.Mileage = mileage)
                .ShouldHaveValidationErrorFor(x => x.Mileage)
                .WithErrorMessage("Mileage must be between 0 and 2,000,000 km.");

        [Theory]
        [InlineData(nameof(CreateVehicleDto.PurchasePrice), "Purchase price")]
        [InlineData(nameof(CreateVehicleDto.ListPrice), "List price")]
        public void Price_Missing_IsRequired(string property, string label) =>
            Validate(d => SetPrice(d, property, null))
                .ShouldHaveValidationErrorFor(property).WithErrorMessage($"{label} is required.");

        [Theory]
        [InlineData(nameof(CreateVehicleDto.PurchasePrice), "Purchase price")]
        [InlineData(nameof(CreateVehicleDto.ListPrice), "List price")]
        public void Price_Zero_IsRejected(string property, string label) =>
            Validate(d => SetPrice(d, property, 0m))
                .ShouldHaveValidationErrorFor(property).WithErrorMessage($"{label} must be greater than zero.");

        [Theory]
        [InlineData(nameof(CreateVehicleDto.PurchasePrice), "Purchase price")]
        [InlineData(nameof(CreateVehicleDto.ListPrice), "List price")]
        public void Price_AboveMaximun_IsRejected(string property, string label) =>
            Validate(d => SetPrice(d, property, CreateVehicleDtoValidator.MaxPrice + 0.01m))
                .ShouldHaveValidationErrorFor(property).WithErrorMessage($"{label} cannot exceed RD$100,000,000.");

        [Theory]
        [InlineData(nameof(CreateVehicleDto.PurchasePrice), "Purchase price")]
        [InlineData(nameof(CreateVehicleDto.ListPrice), "List price")]
        public void Price_MoreThanTwoDecimals_IsRejected(string property, string label) =>
            Validate(d => SetPrice(d, property, 100.555m))
                .ShouldHaveValidationErrorFor(property).WithErrorMessage($"{label} can have at most 2 decimal places.");

        [Theory]
        [InlineData(nameof(CreateVehicleDto.PurchasePrice))]
        [InlineData(nameof(CreateVehicleDto.ListPrice))]
        public void Price_TwoDecimalsAndTrailingZeros_AreValid(string property)
        {
            Validate(d => SetPrice(d, property, 100.55m)).ShouldNotHaveValidationErrorFor(property);
            Validate(d => SetPrice(d, property, 100.500m)).ShouldNotHaveValidationErrorFor(property);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        public void ZoneId_Missing_IsRejected(int? zoneId) =>
            Validate(d => d.ZoneId = zoneId)
                .ShouldHaveValidationErrorFor(x => x.ZoneId).WithErrorMessage("Select a zone.");

        [Theory]
        [InlineData(VehicleStatus.Available)]
        [InlineData(VehicleStatus.InTransit)]
        [InlineData(VehicleStatus.InRepair)]
        public void InitialStatus_Allowed(VehicleStatus status) =>
            Validate(d => d.InitialStatus = status).ShouldNotHaveValidationErrorFor(x => x.InitialStatus);

        [Theory]
        [InlineData(VehicleStatus.Reserved)]
        [InlineData(VehicleStatus.Sold)]
        [InlineData(VehicleStatus.Archived)]
        public void InitialStatus_NotAllowed(VehicleStatus status) =>
            Validate(d => d.InitialStatus = status)
                .ShouldHaveValidationErrorFor(x => x.InitialStatus)
                .WithErrorMessage("A new vehicle must start as Available, In transit or In repair.");

        private TestValidationResult<CreateVehicleDto> Validate(Action<CreateVehicleDto> change)
        {
            var dto = ValidDto();
            change(dto);
            return _validator.TestValidate(dto);
        }

        private static void SetPrice(CreateVehicleDto dto, string property, decimal? value)
        {
            if (property == nameof(CreateVehicleDto.PurchasePrice)) dto.PurchasePrice = value;
            else dto.ListPrice = value;
        }
    }
}
