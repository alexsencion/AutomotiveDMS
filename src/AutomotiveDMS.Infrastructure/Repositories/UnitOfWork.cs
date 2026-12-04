using AutomotiveDMS.Application.Common.Exceptions;
using AutomotiveDMS.Application.Interfaces.Repositories;
using AutomotiveDMS.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace AutomotiveDMS.Infrastructure.Repositories
{
    public sealed partial class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;

        public UnitOfWork(ApplicationDbContext context) => _context = context;

        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 } sql)
            {
                var match = ConstraintNamePattern().Match(sql.Message);
                throw new UniqueConstraintException(match.Success ? match.Groups[1].Value : null, ex);
            }
        }

        [GeneratedRegex(@"(?:unique index|constraint) '([^']+)'", RegexOptions.IgnoreCase)]
        private static partial Regex ConstraintNamePattern();
    }
}
