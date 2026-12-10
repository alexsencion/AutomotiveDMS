using AutomotiveDMS.Application.Common.Exceptions;
using AutomotiveDMS.Application.Interfaces.Repositories;
using AutomotiveDMS.Domain.Entities;
using AutomotiveDMS.Domain.Enums;
using AutomotiveDMS.Domain.ValueObjects;
using AutomotiveDMS.Infrastructure.Identity;
using AutomotiveDMS.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Net;
using System.Text;

namespace AutomotiveDMS.IntegrationTests.Controllers
{
    [Collection(IntegrationTestCollection.Name)]
    public class VehicleCreationTests(WebAppFixture fixture)
        : AuditTestBase(fixture), IClassFixture<WebAppFixture>
    {
        private readonly List<string> _vins = [];

        public override async Task DisposeAsync()
        {
            var vins = _vins.ToArray();

            await WithDbAsync(async db =>
            {
                var ids = await db.Vehicles.Where(v => vins.Contains(v.VIN))
                                            .Select(v => v.Id.ToString()).ToListAsync();

                await db.AuditLogs.Where(a => a.EntityName == "Vehicle" && ids.Contains(a.EntityId)).ExecuteDeleteAsync();
                await db.Vehicles.Where(v => vins.Contains(v.VIN)).ExecuteDeleteAsync();
            });

            await base.DisposeAsync();
        }

        [Fact]
        public void TestVinGenerator_ProducesValidVins()
        {
            for (var i = 0; i < 100; i++)
                Vin.TryCreate(NewTestVin(), out _, out var error).Should().BeTrue(error);
        }

        [Fact]
        public async Task CreatePage_Anonymous_RedirectsToLogin()
        {
            using var client = CreateClient();

            var response = await client.GetAsync("/Vehicles/Create");

            response.StatusCode.Should().Be(HttpStatusCode.Redirect);
            response.Headers.Location!.ToString().Should().Contain("/Account/Login");
        }

        [Theory]
        [InlineData(AppRoles.Admin)]
        [InlineData(AppRoles.Manager)]
        [InlineData(AppRoles.Secretary)]
        public async Task EveryRole_CanAddVehicle_AndIsRecordedAsCreator(string role)
        {
            var (client, userId) = await LoginAsRoleAsync(role);
            using var _ = client;
            var vin = NewVin();

            var response = await PostVehicleAsync(client, vin, await DealershipIdAsync());

            var id = VehicleIdFrom(response);
            var vehicle = await WithDbAsync(db => db.Vehicles.AsNoTracking().SingleAsync(v => v.Id == id));
            vehicle.CreatedBy.Should().Be(userId);
        }

        [Fact]
        public async Task Create_NormalizesVin_AndPersistsAllFields()
        {
            using var admin = await LoginAsAdminAsync();
            var vin = NewVin();
            var zoneId = await DealershipIdAsync();

            var response = await PostVehicleAsync(admin, Formatted(vin), zoneId);

            var vehicle = await WithDbAsync(db => db.Vehicles.AsNoTracking().SingleAsync(v => v.Id == VehicleIdFrom(response)));
            vehicle.Should().BeEquivalentTo(new
            {
                VIN = vin,
                Make = "Toyota",
                Model = "Corolla",
                Year = 2024,
                Color = "White",
                Trim = "LE",
                Mileage = 45000,
                PurchasePrice = 950_000m,
                ListPrice = 1_150_000m,
                ZoneId = zoneId,
                Status = VehicleStatus.Available,
                IsActive = true,
                Notes = "Integration test"
            });
        }

        [Fact]
        public async Task Create_RedirectsToDetails_ShowingFormattedValues()
        {
            using var admin = await LoginAsAdminAsync();
            var vin = NewVin();

            var created = await PostVehicleAsync(admin, vin, await DealershipIdAsync());
            var html = await (await admin.GetAsync(created.Headers.Location)).Content.ReadAsStringAsync();

            html.Should().Contain(vin)
                .And.Contain("RD$ 1,150,000.00")
                .And.Contain("45,000 km")
                .And.Contain("Dealership")
                .And.Contain("Available");
        }

        [Fact]
        public async Task Create_IsAudited_WithRealId_AndCreator()
        {
            using var admin = await LoginAsAdminAsync();
            var adminId = await AdminIdAsync();

            var id = VehicleIdFrom(await PostVehicleAsync(admin, NewVin(), await DealershipIdAsync()));

            var row = (await AuditRowsAsync("Vehicle", id)).Should().ContainSingle().Subject;
            row.Action.Should().Be(AuditAction.Created);
            row.ChangedBy.Should().Be(adminId);
        }

        [Fact]
        public async Task Create_DuplicateVin_InDifferentFormat_IsRejected()
        {
            using var admin = await LoginAsAdminAsync();
            var vin = NewVin();
            var zoneId = await DealershipIdAsync();
            await PostVehicleAsync(admin, vin, zoneId);

            var second = await PostVehicleAsync(admin, Formatted(vin), zoneId);

            second.StatusCode.Should().Be(HttpStatusCode.OK);
            (await second.Content.ReadAsStringAsync()).Should().ContainEquivalentOf("already in inventory");
            (await WithDbAsync(db => db.Vehicles.CountAsync(v => v.VIN == vin))).Should().Be(1);
        }

        [Fact]
        public async Task Create_VinOfArchivedVehicle_IsRejectedWithRestoreHint()
        {
            var vehicleId = await CreateVehicleAsync(await DealershipIdAsync());
            await UpdateVehicleAsync(vehicleId, v => v.IsActive = false);
            var vin = await WithDbAsync(db => db.Vehicles.Where(v => v.Id == vehicleId).Select(v => v.VIN).SingleAsync());
            using var admin = await LoginAsAdminAsync();

            var response = await PostVehicleAsync(admin, vin, await DealershipIdAsync());

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            (await response.Content.ReadAsStringAsync()).Should().ContainEquivalentOf("archived");
        }

        [Fact]
        public async Task Create_InvalidInput_ShowsErrors_AndSavesNothing()
        {
            using var admin = await LoginAsAdminAsync();
            var vin = NewVin();
            var bad = vin[..10] + "Q" + vin[11..];

            var response = await PostVehicleAsync(admin, bad, await DealershipIdAsync(), f => f["Input.Year"] = "1979");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var html = await response.Content.ReadAsStringAsync();
            html.Should().ContainEquivalentOf("cannot contain the letters I, O or Q")
                .And.ContainEquivalentOf("Year must be between 1980");
            (await WithDbAsync(db => db.Vehicles.AnyAsync(v => v.VIN == vin))).Should().BeFalse();

        }

        [Fact]
        public async Task Create_InactiveZone_IsRejected()
        {
            var zoneId = await CreateZoneAsync();
            await UpdateZoneAsync(zoneId, z => z.IsActive = false);
            using var admin = await LoginAsAdminAsync();
            var vin = NewVin();

            var response = await PostVehicleAsync(admin, vin, zoneId);

            (await response.Content.ReadAsStringAsync()).Should().ContainEquivalentOf("Select a valid zone");
            (await WithDbAsync(db => db.Vehicles.AnyAsync(v => v.VIN == vin))).Should().BeFalse();
        }

        [Fact]
        public async Task Create_DisallowedInitialStatus_IsRejected()
        {
            using var admin = await LoginAsAdminAsync();
            var vin = NewVin();

            var response = await PostVehicleAsync(admin, vin, await DealershipIdAsync(),
                f => f["Input.InitialStatus"] = nameof(VehicleStatus.Sold));

            (await response.Content.ReadAsStringAsync()).Should().ContainEquivalentOf("must start as Available");
            (await WithDbAsync(db => db.Vehicles.AnyAsync(v => v.VIN == vin))).Should().BeFalse();
        }

        [Fact]
        public async Task CreatePage_ListsActiveZonesOnly()
        {
            var inactiveId = await CreateZoneAsync();
            await UpdateZoneAsync(inactiveId, z => z.IsActive = false);
            var inactiveName = await WithDbAsync(db => db.Zones.Where(z => z.Id == inactiveId).Select(z => z.Name).SingleAsync());
            using var admin = await LoginAsAdminAsync();

            var html = await (await admin.GetAsync("/Vehicles/Create")).Content.ReadAsStringAsync();

            html.Should().Contain("Dealership").And.Contain("Repair Shop").And.NotContain(inactiveName);
        }

        [Fact]
        public async Task Details_UnknownId_Returns404()
        {
            using var admin = await LoginAsAdminAsync();

            (await admin.GetAsync("/Vehicles/Details/999999999")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task UnitOfWork_DuplicateVin_ThrowsUniqueConstraintException_NamingTheIndex()
        {
            var zoneId = await DealershipIdAsync();
            var vehicleId = await CreateVehicleAsync(zoneId);
            var vin = await WithDbAsync(db => db.Vehicles.Where(v => v.Id == vehicleId).Select(v => v.VIN).SingleAsync());

            using var scope = Fixture.Services.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IVehicleRepository>();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            await repository.AddAsync(new Vehicle
            {
                VIN = vin,
                Make = "Toyota",
                Model = "Corolla",
                Year = 2024,
                PurchasePrice = 1m,
                ListPrice = zoneId,
                Status = VehicleStatus.Available
            });

            var act = () => unitOfWork.SaveChangesAsync();

            (await act.Should().ThrowAsync<UniqueConstraintException>())
                .Which.ConstraintName.Should().Be("IX_Vehicles_VIN");
        }

        private string NewVin()
        {
            var vin = NewTestVin();
            _vins.Add(vin);
            return vin;
        }

        private static string Formatted(string vin) =>
            string.Join("-", vin.ToLowerInvariant().Chunk(6).Select(c => new string(c)));

        private Task<int> DealershipIdAsync() =>
            WithDbAsync(db => db.Zones.Where(z => z.Name == "Dealership").Select(z => z.Id).SingleAsync());

        private async Task<(HttpClient Client, string UserId)> LoginAsRoleAsync(string role)
        {
            if (role == AppRoles.Admin)
                return (await LoginAsAdminAsync(), await AdminIdAsync());

            var (id, email) = await CreateUserDirectlyAsync(role);
            return (await LoginAsync(email, KnownPassword), id);
        }

        private static async Task<HttpResponseMessage> PostVehicleAsync(
            HttpClient client, string vin, int zoneId, Action<Dictionary<string, string>>? tweak = null)
        {
            var fields = new Dictionary<string, string>
            {
                ["Input.Vin"] = vin,
                ["Input.Make"] = "Toyota",
                ["Input.Model"] = "Corolla",
                ["Input.Year"] = "2024",
                ["Input.Color"] = "White",
                ["Input.Trim"] = "LE",
                ["Input.Mileage"] = "45000",
                ["Input.PurchasePrice"] = "950000",
                ["Input.ListPrice"] = "1150000",
                ["Input.ZoneId"] = zoneId.ToString(),
                ["Input.InitialStatus"] = nameof(VehicleStatus.Available),
                ["Input.Notes"] = "Integration test"
            };
            tweak?.Invoke(fields);
            fields["__RequestVerificationToken"] = await GetAntiForgeryTokenAsync(client, "/Vehicles/Create");

            return await client.PostAsync("/Vehicles/Create", new FormUrlEncodedContent(fields));
        }

        private static int VehicleIdFrom(HttpResponseMessage response)
        {
            response.StatusCode.Should().Be(HttpStatusCode.Redirect, "a valid vehicle should be saved");
            var location = response.Headers.Location!.ToString();
            location.Should().Contain("/Vehicles/Details/");
            return int.Parse(location[(location.LastIndexOf('/') + 1)..]);
        }
    }
}
