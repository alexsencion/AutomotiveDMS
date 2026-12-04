using AutoMapper;
using AutomotiveDMS.Application.DTOs.Vehicle;
using AutomotiveDMS.Domain.Entities;
using AutomotiveDMS.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace AutomotiveDMS.Application.Mappings
{
    public class VehicleProfile : Profile
    {
        public VehicleProfile()
        {
            CreateMap<CreateVehicleDto, Vehicle>(MemberList.Source)
                .ForMember(d => d.Status, o => o.MapFrom(s => s.InitialStatus))
                .ForSourceMember(s => s.InitialStatus, o => o.DoNotValidate())
                .ForMember(d => d.VIN, o => o.Ignore())
                .ForSourceMember(s => s.Vin, o => o.DoNotValidate());

            CreateMap<Vehicle, VehicleDetailDto>();

            CreateMap<Zone, ZoneOptionDto>();
        }
    }
}
