using AutomotiveDMS.Application.DTOs.Vehicle;
using AutomotiveDMS.Application.Interfaces.Services;
using AutomotiveDMS.Application.Validators.Vehicle;
using AutomotiveDMS.Web.Extensions;
using AutomotiveDMS.Web.ViewModels.Vehicles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AutomotiveDMS.Web.Controllers
{
    [Authorize(Policy = "CanManageVehicles")]
    public class VehiclesController : Controller
    {
        private const string InputPrefix = "Input";

        private readonly IVehicleService _vehicles;

        public VehiclesController(IVehicleService vehicles) => _vehicles = vehicles;

        [HttpGet]
        public async Task<IActionResult> Create(CancellationToken cancellationToken) =>
            View(await BuildCreateModelAsync(new CreateVehicleDto(), cancellationToken));

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind(Prefix = InputPrefix)] CreateVehicleDto input, CancellationToken cancellationToken)
        {
            if (ModelState.IsValid)
            {
                var result = await _vehicles.CreateAsync(input, cancellationToken);

                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] = "Vehicle added to inventory.";
                    return RedirectToAction(nameof(Details), new { id = result.Value });
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        error.Field is null ? string.Empty : $"{InputPrefix}.{error.Field}", error.Message);
                }
            }

            return View(await BuildCreateModelAsync(input, cancellationToken));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
        {
            var vehicle = await _vehicles.GetDetailsAsync(id, cancellationToken);
            return vehicle is null ? NotFound() : View(vehicle);
        }

        private async Task<CreateVehicleViewModel> BuildCreateModelAsync(
            CreateVehicleDto input, CancellationToken cancellationToken)
        {
            var zones = await _vehicles.GetZoneOptionsAsync(cancellationToken);

            return new CreateVehicleViewModel
            {
                Input = input,
                Zones = zones.Select(z => new SelectListItem(z.Name, z.Id.ToString())),
                Statuses = CreateVehicleDtoValidator.AllowedInitialStatuses
                    .Select(s => new SelectListItem(VehicleStatusDisplay.Label(s), s.ToString()))
            };
        }
    }
}
