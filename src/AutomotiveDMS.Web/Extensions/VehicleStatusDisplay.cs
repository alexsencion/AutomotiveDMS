using AutomotiveDMS.Domain.Enums;

namespace AutomotiveDMS.Web.Extensions
{
    public static class VehicleStatusDisplay
    {
        public static string Label(VehicleStatus status) => status switch
        {
            VehicleStatus.Available => "Available",
            VehicleStatus.Reserved => "Reserved",
            VehicleStatus.Sold => "Sold",
            VehicleStatus.InRepair => "In repair",
            VehicleStatus.InTransit => "In transit",
            VehicleStatus.Archived => "Archived",
            _                      => status.ToString()
        };

        public static string Badge(VehicleStatus status) => status switch
        {
            VehicleStatus.Available => "text-bg-success",
            VehicleStatus.Reserved => "text-bg-warning",
            VehicleStatus.Sold => "text-bg-primary",
            VehicleStatus.InRepair => "text-bg-danger",
            VehicleStatus.InTransit => "text-bg-info",
            VehicleStatus.Archived => "text-bg-secondary",
            _                      => "text-bg-secondary",
        };
    }
}
