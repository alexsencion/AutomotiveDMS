using AutoMapper;
using AutomotiveDMS.Application.DTOs.Vehicle;
using AutomotiveDMS.Domain.Entities;
using AutomotiveDMS.Domain.Enums;
using AutomotiveDMS.UnitTests.Fixtures;
using FluentAssertions;
using System;
using System.Collections.Generic;
using System.Text;

namespace AutomotiveDMS.UnitTests.Application.Mappings
{
    public class MappingConfigurationTests
    {
        private readonly IMapper _mapper = MapperFactory.Create();

        [Fact]
        public void Configuration_IsValid() =>
            MapperFactory.CreateConfiguration().AssertConfigurationIsValid();

        [Fact]
        public void CreateVehicleDto_MapsToVehicle_WithoutCopyingRawVin()
        {
            var dto = new CreateVehicleDto
            {
                Vin = "1hg-cm826-33a004352",
                Make = "Toyota",
                Model = "Corolla",
                Year = 2024,
                Color = "White",
                Trim = "LE",
                Mileage = 45000,
                PurchasePrice = 950_000m,
                ListPrice = 1_150_000m,
                ZoneId = 3,
                InitialStatus = VehicleStatus.InTransit,
                Notes = "Arriving Friday"
            };

            var vehicle = _mapper.Map<Vehicle>(dto);

            vehicle.VIN.Should().BeEmpty("the service sets the normalized VIN, never the raw input");
            vehicle.Status.Should().Be(VehicleStatus.InTransit);
            vehicle.Should().BeEquivalentTo(new
            {
                Make = "Toyota",
                Model = "Corolla",
                Year = 2024,
                Color = "White",
                Trim = "LE",
                Mileage = 45000,
                PurchasePrice = 950_000m,
                ListPrice = 1_150_000m,
                ZoneId = 3,
                Notes = "Arriving Friday",
                Id = 0
            });
        }

        [Fact]
        public void Vehicle_MapsToDetailDto_FlatteningZoneName()
        {
            var vehicle = new Vehicle
            {
                Id = 7,
                VIN = "1HGCM82633A004352",
                Make = "Toyota",
                Year = 2024,
                Status = VehicleStatus.Available,
                ListPrice = 1_150_000m,
                Zone = new Zone { Name = "Dealership" }
            };

            var dto = _mapper.Map<VehicleDetailDto>(vehicle);

            dto.ZoneName.Should().Be("Dealership");
            dto.Id.Should().Be(7);
            dto.Vin.Should().Be("1HGCM82633A004352");
            dto.Status.Should().Be(VehicleStatus.Available);
        }

        [Fact]
        public void Zone_MapsToZoneOption() =>
            _mapper.Map<ZoneOptionDto>(new Zone { Id = 2, Name = "Repair Shop" })
                .Should().BeEquivalentTo(new { Id = 2, Name = "Repair Shop" });
    }
}
