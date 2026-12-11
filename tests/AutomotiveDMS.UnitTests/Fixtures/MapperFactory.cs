using AutoMapper;
using AutomotiveDMS.Application.Mappings;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.Collections.Generic;
using System.Text;

namespace AutomotiveDMS.UnitTests.Fixtures
{
    public static class MapperFactory
    {
        public static MapperConfiguration CreateConfiguration() =>
            new(cfg => cfg.AddMaps(typeof(VehicleProfile).Assembly), NullLoggerFactory.Instance);

        public static IMapper Create() => CreateConfiguration().CreateMapper();
    }
}
