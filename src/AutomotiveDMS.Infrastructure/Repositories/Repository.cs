using AutomotiveDMS.Application.Interfaces.Repositories;
using AutomotiveDMS.Domain.Common;
using AutomotiveDMS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace AutomotiveDMS.Infrastructure.Repositories
{
    public class Repository<T> : IRepository<T> where T : BaseEntity
    {
        protected readonly ApplicationDbContext Context;

        public Repository(ApplicationDbContext context) => Context = context;

        protected DbSet<T> Set => Context.Set<T>();

        public async Task AddAsync(T entity, CancellationToken cancellationToken = default) =>
            await Set.AddAsync(entity, cancellationToken);

        public Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Set.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }
}
