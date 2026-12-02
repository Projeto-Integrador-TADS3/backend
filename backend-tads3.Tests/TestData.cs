namespace BackendTests;

using System.Security.Claims;
using Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models;
using Models.Enums;

internal static class TestData
{
    public static AppDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options, new HttpContextAccessor());
    }

    public static ClaimsPrincipal User(string role) => new(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Name, $"Usuário {role}"),
            new Claim(ClaimTypes.Role, role)
        ],
        authenticationType: "Test"));

    public static T WithUser<T>(this T controller, string role) where T : ControllerBase
    {
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = User(role) }
        };
        return controller;
    }

    public static readonly TechnologyModel Technology = new("Tecnologia");

    public static EquipmentModel Equipment(bool accredited = false, EquipmentType type = EquipmentType.Ensaio)
    {
        var manufacturerId = Guid.NewGuid();
        var model = new ManufacturerModelEntry(manufacturerId, "Modelo X");
        var equipment = new EquipmentModel("Equipamento", manufacturerId, model, type, accredited);
        equipment.SyncTechnologies([(Technology, "Escopo")]);
        return equipment;
    }

    public static ServiceModel Service(EquipmentModel equipment, decimal price = 100m, ServiceType type = ServiceType.Interno) =>
        new(equipment.Id, Technology, price, 10, type, 2m, 3m);

    public static ProposalModel Proposal(Guid? companyId = null, Guid? userId = null) => new(
        companyId ?? Guid.NewGuid(),
        userId ?? Guid.NewGuid(),
        "v26-0001",
        new ProposalClientSnapshot("Cliente", "", "", "", "", "", "", "", "", "", 1, null, "", "", "", ""),
        null);

    public static ProposalItemModel Item(ProposalModel proposal, int order, bool accredited = false, int services = 1)
    {
        var equipment = Equipment(accredited);
        var lines = Enumerable.Range(0, services)
            .Select(i => Service(equipment, 100m + i, i % 2 == 0 ? ServiceType.Interno : ServiceType.Externo))
            .ToList();
        return ProposalItemModel.FromCatalog(proposal.Id, order, equipment, equipment.Technologies.First(), 1, 0, lines);
    }
}
