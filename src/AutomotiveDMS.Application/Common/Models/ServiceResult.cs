using System;
using System.Collections.Generic;
using System.Text;

namespace AutomotiveDMS.Application.Common.Models
{
    public sealed record ServiceError(string? Field, string Message);

    public sealed class ServiceResult<T>
    {
        public bool Succeeded { get; }
        public T? Value { get; }
        public IReadOnlyList<ServiceError> Errors { get; }

        private ServiceResult(bool succeeded, T? value, IReadOnlyList<ServiceError> errors)
        {
            Succeeded = succeeded;
            Value = value;
            Errors = errors;
        }

        public static ServiceResult<T> Success(T value) => new(true, value, []);
        public static ServiceResult<T> Failure(IEnumerable<ServiceError> errors) => new(false, default, errors.ToList());
        public static ServiceResult<T> Failure(string? field, string message) => Failure([new ServiceError(field, message)]);
    }
}
