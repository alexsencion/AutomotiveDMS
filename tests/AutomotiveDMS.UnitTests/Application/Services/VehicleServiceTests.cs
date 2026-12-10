using AutomotiveDMS.Application.Common.Exceptions;
using AutomotiveDMS.Application.Common.Models;
using AutomotiveDMS.Application.DTOs.Vehicle;
using AutomotiveDMS.Application.Interfaces.Repositories;
using AutomotiveDMS.Application.Services;
using AutomotiveDMS.Application.Validators.Vehicle;
using AutomotiveDMS.Domain.Entities;
using AutomotiveDMS.Domain.Enums;
using AutomotiveDMS.UnitTests.Application.Validators;
using AutomotiveDMS.UnitTests.Fixtures;
using FluentAssertions;
using Moq;
using System;
using System.Collections.Generic;
using System.Text;

namespace AutomotiveDMS.UnitTests.Application.Services
{
    public class VehicleServiceTests
    {
        private const string NormalizedVin = "1HGCM82633A004352";

        private readonly Mock<IVehicleRepository> _vehicles = new();
        private readonly Mock<IZoneRepository> _zones = new();
        private readonly Mock<IUnitOfWork> _unitOfWork = new();
        private readonly VehicleService _service;

        private Vehicle? _added;

        public VehicleServiceTests()
        {
            _service = new VehicleService(
                _vehicles.Object, _zones.Object, _unitOfWork.Object,
                MapperFactory.Create(),
                new CreateVehicleDtoValidator(new FixedTimeProvider(new DateTimeOffset(2026, 6, 15, 0, 0, 0, TimeSpan.Zero))));

            _vehicles.Setup(r => r.FindByVinAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Vehicle?)null);
            _zones.Setup(r => r.IsActiveAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            _vehicles.Setup(r => r.AddAsync(It.IsAny<Vehicle>(), It.IsAny<CancellationToken>()))
                .Callback<Vehicle, CancellationToken>((v, _) => _added = v)
                .Returns(Task.CompletedTask);

            _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
                        .Callback(() => _added!.Id = 42)
                        .ReturnsAsync(1);
        }

        [Fact]
        public async Task Create_Valid_SavesNormalizedVehicle_AndReturnsItsId()
        {
            var dto = CreateVehicleDtoValidatorTests.ValidDto();
            dto.Vin = "1hg-cm826-33a004352";
            dto.InitialStatus = VehicleStatus.InTransit;

            var result = await _service.CreateAsync(dto);

            result.Succeeded.Should().BeTrue();
            result.Value.Should().Be(42);

            _added.Should().NotBeNull();
            _added!.VIN.Should().Be(NormalizedVin);
            _added.Status.Should().Be(VehicleStatus.InTransit);
            _added.IsActive.Should().BeTrue();
            _added.ListPrice.Should().Be(dto.ListPrice!.Value);

            _vehicles.Verify(r => r.FindByVinAsync(NormalizedVin, It.IsAny<CancellationToken>()), Times.Once);
            _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Create_InvalidInput_ReturnsFieldErrors_AndTouchesNoRepository()
        {
            var dto = CreateVehicleDtoValidatorTests.ValidDto();
            dto.Vin = "1HGCM82633AO04352";
            dto.Year = null;

            var result = await _service.CreateAsync(dto);

            result.Succeeded.Should().BeFalse();
            result.Errors.Select(e => e.Field).Should().Contain([nameof(CreateVehicleDto.Vin), nameof(CreateVehicleDto.Year)]);

            _vehicles.Verify(r => r.FindByVinAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
            _vehicles.Verify(r => r.AddAsync(It.IsAny<Vehicle>(), It.IsAny<CancellationToken>()), Times.Never);
            _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Create_VinOfActivateVehicle_IsRejected()
        {
            _vehicles.Setup(r => r.FindByVinAsync(NormalizedVin, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Vehicle { Id = 5, VIN = NormalizedVin, IsActive = true });

            var result = await _service.CreateAsync(CreateVehicleDtoValidatorTests.ValidDto());

            result.Errors.Should().ContainSingle().Which.Should().Be(new ServiceError(
                nameof(CreateVehicleDto.Vin), $"A vehicle with VIN {NormalizedVin} is already in inventory."));
            AssertNothingSaved();
        }

        [Fact]
        public async Task Create_InactiveOrUnknownZone_IsRejected()
        {
            _zones.Setup(r => r.IsActiveAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

            var result = await _service.CreateAsync(CreateVehicleDtoValidatorTests.ValidDto());

            result.Errors.Should().ContainSingle().Which.Should().Be(new ServiceError(
                nameof(CreateVehicleDto.ZoneId), "Select a valid zone."));
            AssertNothingSaved();
        }

        [Fact]
        public async Task Create_VinAddedConcurrently_ReturnsDuplicateError_InsteadOfThrowing()
        {
            _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new UniqueConstraintException("IX_Vehicles_VIN", new Exception("duplicate")));

            var result = await _service.CreateAsync(CreateVehicleDtoValidatorTests.ValidDto());

            result.Succeeded.Should().BeFalse();
            result.Errors.Should().ContainSingle().Which.Message.Should().Contain("already in inventory");
        }

        [Fact]
        public async Task Create_OtherUniqueConstraint_IsNotSwallowed()
        {
            _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new UniqueConstraintException("IX_Something_Else", new Exception("duplicate")));

            var act = () => _service.CreateAsync(CreateVehicleDtoValidatorTests.ValidDto());

            await act.Should().ThrowAsync<UniqueConstraintException>();
        }

        [Fact]
        public async Task Create_NullDto_Throws()
        {
            var act = () => _service.CreateAsync(null!);

            await act.Should().ThrowAsync<ArgumentNullException>();
        }

        [Fact]
        public async Task GetDetails_UnknownId_ReturnsNull()
        {
            _vehicles.Setup(r => r.GetWithZoneAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((Vehicle?)null);

            (await _service.GetDetailsAsync(99)).Should().BeNull();
        }

        [Fact]
        public async Task GetDetails_Found_MapsIncludingZoneName()
        {
            _vehicles.Setup(r => r.GetWithZoneAsync(7, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Vehicle { Id = 7, VIN = NormalizedVin, Zone = new Zone { Name = "Dealership" } });

            var dto = await _service.GetDetailsAsync(7);

            dto!.ZoneName.Should().Be("Dealership");
            dto.Vin.Should().Be(NormalizedVin);
        }

        [Fact]
        public async Task GetZoneOptions_MapsActiveZones()
        {
            _zones.Setup(r => r.GetActiveAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync([new Zone { Id = 1, Name = "Dealership" }, new Zone { Id = 2, Name = "In Transit" }]);

            var options = await _service.GetZoneOptionsAsync();

            options.Select(o => o.Name).Should().Equal("Dealership", "In Transit");
        }

        private void AssertNothingSaved()
        {
            _vehicles.Verify(r => r.AddAsync(It.IsAny<Vehicle>(), It.IsAny<CancellationToken>()), Times.Never);
            _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}
