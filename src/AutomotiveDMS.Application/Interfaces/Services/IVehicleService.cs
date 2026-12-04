using AutomotiveDMS.Application.Common.Models;
using AutomotiveDMS.Application.DTOs.Vehicle;
using System;
using System.Collections.Generic;
using System.Text;

namespace AutomotiveDMS.Application.Interfaces.Services
{
    public interface IVehicleService
    {
        Task<ServiceResult<int>> CreateAsync(CreateVehicleDto dto, CancellationToken cancellationToken = default);

        Task<VehicleDetailDto?> GetDetailsAsync(int id,  CancellationToken cancellationToken = default);
        
        Task<IReadOnlyList<ZoneOptionDto>> GetZoneOptionsAsync(CancellationToken cancellationToken = default);
    }
}
