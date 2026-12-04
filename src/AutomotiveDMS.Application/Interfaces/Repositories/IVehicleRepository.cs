using AutomotiveDMS.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace AutomotiveDMS.Application.Interfaces.Repositories
{
    public interface IVehicleRepository : IRepository<Vehicle>
    {
        Task<Vehicle?> FindByVinAsync(string normalizedVin, CancellationToken cancellationToken = default);

        Task<Vehicle?> GetWithZoneAsync(int id, CancellationToken cancellationToken = default);
    }
}
