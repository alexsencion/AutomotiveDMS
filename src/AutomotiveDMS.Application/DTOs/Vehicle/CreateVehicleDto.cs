using AutomotiveDMS.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace AutomotiveDMS.Application.DTOs.Vehicle
{
    public class CreateVehicleDto
    {
        public string Vin { get; set; } = string.Empty;
        public string Make { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public int? Year { get; set; }
        public string? Color { get; set; }
        public string? Trim { get; set; }
        public int? Mileage { get; set; }
        public decimal? PurchasePrice { get; set; }
        public decimal? ListPrice { get; set; }
        public int? ZoneId { get; set; }
        public VehicleStatus InitialStatus { get; set; } = VehicleStatus.Available;
        public string? Notes { get; set; }
    }
}
