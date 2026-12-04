using System;
using System.Collections.Generic;
using System.Text;

namespace AutomotiveDMS.Application.Common.Exceptions
{
    public sealed class UniqueConstraintException(string? constraintName, Exception innerException)
        : Exception($"Unique constraint '{constraintName}' was violated.", innerException)
    {
        public string? ConstraintName { get; } = constraintName;
    }
}
