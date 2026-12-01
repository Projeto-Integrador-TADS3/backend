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

    public static EquipmentModel Equipment()
    {
        var analysis = new CriticalAnalysisModel("Análise", "Conteúdo", 2m, 3m);
        var equipment = new EquipmentModel("Equipamento", Guid.NewGuid(), "Modelo X", "Requisito", "Escopo", analysis.Id);
        typeof(EquipmentModel).GetProperty(nameof(EquipmentModel.CriticalAnalysis))!.SetValue(equipment, analysis);
        equipment.Technologies.Add(new EquipmentTechnologyModel(equipment.Id, "Tecnologia", "Descrição"));
        return equipment;
    }

    public static ServiceModel Service(EquipmentModel equipment, ServiceClassification? classification, string description = "Serviço")
    {
        var service = new ServiceModel(equipment.Id, description, 100m, 10, ServiceType.Interno);
        service.UpdateClassification(classification);
        return service;
    }

    public static ProposalModel Proposal(Guid? companyId = null, Guid? userId = null) => new(
        companyId ?? Guid.NewGuid(),
        userId ?? Guid.NewGuid(),
        "v26-0001",
        new ProposalClientSnapshot("Cliente", "", "", "", "", "", "", "", "", "", 1, null, "", "", "", ""),
        null);

    public static ProposalItemModel Item(ProposalModel proposal, int order, params ServiceModel[] services)
    {
        var equipment = Equipment();
        var rebound = services
            .Select(s =>
            {
                var copy = new ServiceModel(equipment.Id, s.Description, s.Price, s.DeadlineDays, s.Type);
                copy.UpdateClassification(s.Classification);
                return copy;
            })
            .ToList();
        return ProposalItemModel.FromCatalog(proposal.Id, order, equipment, equipment.Technologies.First(), 1, 0, rebound);
    }
}
