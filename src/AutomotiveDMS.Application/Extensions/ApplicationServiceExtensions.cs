using AutoMapper;
using AutomotiveDMS.Application.Interfaces.Services;
using AutomotiveDMS.Application.Mappings;
using AutomotiveDMS.Application.Services;
using AutomotiveDMS.Application.Validators.Vehicle;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace AutomotiveDMS.Application.Extensions
{
    public static class ApplicationServiceExtensions
    {
        public static IServiceCollection AddApplicationServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddAutoMapper(
                cfg => { },
                typeof(VehicleProfile)
            );

            services.AddValidatorsFromAssembly(
                typeof(CreateVehicleDtoValidator).Assembly);

            services.AddScoped<IVehicleService, VehicleService>();
            services.AddScoped<ICustomerService, CustomerService>();
            services.AddScoped<IFinancingService, FinancingService>();
            services.AddScoped<IPaymentService, PaymentService>();

            services.TryAddSingleton(TimeProvider.System);

            services.AddAutoMapper(
                cfg => cfg.LicenseKey = configuration["AutoMapper:LicenseKey"],
                typeof(VehicleProfile).Assembly);

            return services;
        }
    }
}
