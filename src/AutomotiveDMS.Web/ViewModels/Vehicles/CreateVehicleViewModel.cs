using AutomotiveDMS.Application.DTOs.Vehicle;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AutomotiveDMS.Web.ViewModels.Vehicles
{
    public class CreateVehicleViewModel
    {
        public CreateVehicleDto Input { get; set; } = new();
        public IEnumerable<SelectListItem> Zones { get; set; } = [];
        public IEnumerable<SelectListItem> Statuses { get; set; } = [];
    }
}
