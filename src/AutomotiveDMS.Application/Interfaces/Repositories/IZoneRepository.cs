using AutomotiveDMS.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace AutomotiveDMS.Application.Interfaces.Repositories
{
    public interface IZoneRepository : IRepository<Zone>
    {
        Task<IReadOnlyList<Zone>> GetActiveAsync(CancellationToken cancellationToken = default);
        Task<bool> IsActiveAsync(int id, CancellationToken cancellationToken = default);
    }
}
