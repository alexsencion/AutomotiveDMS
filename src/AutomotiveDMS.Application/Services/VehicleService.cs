using AutoMapper;
using AutomotiveDMS.Application.Common.Exceptions;
using AutomotiveDMS.Application.Common.Models;
using AutomotiveDMS.Application.DTOs.Vehicle;
using AutomotiveDMS.Application.Interfaces.Repositories;
using AutomotiveDMS.Application.Interfaces.Services;
using AutomotiveDMS.Domain.Entities;
using AutomotiveDMS.Domain.ValueObjects;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace AutomotiveDMS.Application.Services
{
    public sealed class VehicleService : IVehicleService
    {
        private const string VinIndexName = "IX_Vehicles_VIN";

        private readonly IVehicleRepository _vehicles;
        private readonly IZoneRepository _zones;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IValidator<CreateVehicleDto> _validator;

        public VehicleService(IVehicleRepository vehicles, IZoneRepository zones, IUnitOfWork unitOfWork, IMapper mapper, IValidator<CreateVehicleDto> validator)
        {
            _vehicles = vehicles;
            _zones = zones;
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _validator = validator;
        }

        public async Task<ServiceResult<int>> CreateAsync(CreateVehicleDto dto, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(dto);

            var validation = await _validator.ValidateAsync(dto, cancellationToken);
            if (!validation.IsValid)
            {
                return ServiceResult<int>.Failure(
                    validation.Errors.Select(e => new ServiceError(e.PropertyName, e.ErrorMessage)));
            }

            var vin = Vin.Create(dto.Vin);

            var existing = await _vehicles.FindByVinAsync(vin.Value, cancellationToken);
            if (existing is not null)
            {
                return DuplicateVin(vin, existing.IsActive);
            }

            if (!await _zones.IsActiveAsync(dto.ZoneId!.Value, cancellationToken))
            {
                return ServiceResult<int>.Failure(nameof(dto.ZoneId), "Select a valid zone.");
            }

            var vehicle = _mapper.Map<Vehicle>(dto);
            vehicle.VIN = vin.Value;
            vehicle.IsActive = true;

            await _vehicles.AddAsync(vehicle, cancellationToken);

            try
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (UniqueConstraintException ex) when (ex.ConstraintName == VinIndexName)
            {
                return DuplicateVin(vin, isActive: false);
            }

            return ServiceResult<int>.Success(vehicle.Id);
        }

        public async Task<VehicleDetailDto?> GetDetailsAsync(int id, CancellationToken cancellationToken = default)
        {
            var vehicle = await _vehicles.GetWithZoneAsync(id, cancellationToken);
            return vehicle is null ? null : _mapper.Map<VehicleDetailDto>(vehicle);
        }

        public async Task<IReadOnlyList<ZoneOptionDto>> GetZoneOptionsAsync(CancellationToken cancellationToken = default) =>
            _mapper.Map<IReadOnlyList<ZoneOptionDto>>(await _zones.GetActiveAsync(cancellationToken));
            

        private static ServiceResult<int> DuplicateVin(Vin vin, bool isActive) =>
            ServiceResult<int>.Failure(nameof(CreateVehicleDto.Vin), isActive
                ? $"A vehicle with VIN {vin} is already in inventory."
                : $"VIN {vin} belongs to an archived vehicle. Restore that vehicle instead of adding it again.");
    }
}
