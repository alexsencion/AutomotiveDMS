using AutomotiveDMS.Application.Interfaces.Repositories;
using AutomotiveDMS.Domain.Entities;
using AutomotiveDMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace AutomotiveDMS.Infrastructure.Repositories
{
    public class VehicleRepository : Repository<Vehicle>, IVehicleRepository
    {
        public VehicleRepository(ApplicationDbContext context) : base(context)
        {
        }

        public Task<Vehicle?> FindByVinAsync(string normalizedVin, CancellationToken cancellationToken = default) =>
            Set.AsNoTracking().FirstOrDefaultAsync(v => v.VIN == normalizedVin, cancellationToken);

        public Task<Vehicle?> GetWithZoneAsync(int id, CancellationToken cancellationToken = default) => 
            Set.AsNoTracking().Include(v => v.Zone).FirstOrDefaultAsync(v => v.Id == id, cancellationToken);
    }
}
