using AutomotiveDMS.Application.Interfaces.Repositories;
using AutomotiveDMS.Domain.Entities;
using AutomotiveDMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace AutomotiveDMS.Infrastructure.Repositories
{
    public class ZoneRepository : Repository<Zone>, IZoneRepository
    {
        public ZoneRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<IReadOnlyList<Zone>> GetActiveAsync(CancellationToken cancellationToken = default) =>
            await Set.AsNoTracking().Where(z => z.IsActive).OrderBy(z => z.Name).ToListAsync(cancellationToken);

        public Task<bool> IsActiveAsync(int id, CancellationToken cancellationToken = default) =>
            Set.AnyAsync(z => z.Id == id && z.IsActive, cancellationToken);
    }
}
