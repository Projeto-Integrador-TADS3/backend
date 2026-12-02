namespace BackendTests;

using Controllers;
using DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models;
using Models.Enums;
using Xunit;

public class ServicesControllerTests
{
    private static async Task<(Data.AppDbContext Context, EquipmentModel Equipment)> SeedAsync(bool accredited = false)
    {
        var context = TestData.NewContext();
        var manufacturer = new ManufacturerModel("Fabricante");
        var model = new ManufacturerModelEntry(manufacturer.Id, "Modelo");
        var technology = new TechnologyModel("Wi-Fi");
        var equipment = new EquipmentModel("Equipamento", manufacturer.Id, model, EquipmentType.Ensaio, accredited);
        equipment.SyncTechnologies([(technology, "<p>Escopo Wi-Fi</p>")]);
        context.Manufacturers.Add(manufacturer);
        context.ManufacturerModels.Add(model);
        context.Technologies.Add(technology);
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();
        return (context, equipment);
    }

    private static CreateServiceRequest Request(EquipmentModel equipment, ServiceType type, decimal price = 150m) => new()
    {
        EquipmentId = equipment.Id,
        TechnologyId = equipment.Technologies.First().TechnologyId,
        Price = price,
        DeadlineDays = 10,
        Type = type,
        EngineerHours = 4m,
        TechnicianHours = 6m
    };

    private static CreateEquipmentRequest Payload(EquipmentModel equipment) => new()
    {
        Name = equipment.Name,
        ManufacturerId = equipment.ManufacturerId,
        Model = equipment.Model,
        Type = equipment.Type,
        IsAccredited = equipment.IsAccredited,
        Technologies = equipment.Technologies
            .Select(t => new EquipmentTechnologyRequest { TechnologyId = t.TechnologyId, Name = t.Name, Scope = t.Description })
            .ToList()
    };

    private static int? StatusOf(ActionResult<ServiceDto> result) => result.Result switch
    {
        ObjectResult o => o.StatusCode,
        StatusCodeResult s => s.StatusCode,
        _ => null
    };

    private static ServiceDto Created(ActionResult<ServiceDto> result) =>
        (ServiceDto)((CreatedAtActionResult)result.Result!).Value!;

    [Fact]
    public async Task Engenheiro_cria_servico_com_horas_operacionais()
    {
        var (context, equipment) = await SeedAsync();
        var controller = new ServicesController(context).WithUser("Engenheiro");

        var result = await controller.Create(Request(equipment, ServiceType.Externo));

        Assert.Equal(201, StatusOf(result));
        var saved = await context.Services.SingleAsync();
        Assert.Equal(4m, saved.EngineerHours);
        Assert.Equal(6m, saved.TechnicianHours);
        Assert.Equal(0m, saved.Price);
        Assert.Equal("Ensaio de Wi-Fi — Equipamento", Created(result).Label);
    }

    [Fact]
    public async Task Engenheiro_cria_servico_interno()
    {
        var (context, equipment) = await SeedAsync();
        var controller = new ServicesController(context).WithUser("Engenheiro");

        Assert.Equal(201, StatusOf(await controller.Create(Request(equipment, ServiceType.Interno))));
    }

    [Fact]
    public async Task Comercial_nao_cria_servico()
    {
        var (context, equipment) = await SeedAsync();
        var controller = new ServicesController(context).WithUser("Comercial");

        var result = await controller.Create(Request(equipment, ServiceType.Interno));

        Assert.Equal(403, StatusOf(result));
        Assert.Equal(0, await context.Services.CountAsync());
    }

    [Fact]
    public async Task Admin_nao_cria_servico_externo()
    {
        var (context, equipment) = await SeedAsync();
        var controller = new ServicesController(context).WithUser("Admin");

        Assert.Equal(403, StatusOf(await controller.Create(Request(equipment, ServiceType.Externo))));
    }

    [Fact]
    public async Task Comercial_altera_somente_a_secao_de_preco()
    {
        var (context, equipment) = await SeedAsync();
        var service = new ServiceModel(equipment.Id, await context.Technologies.SingleAsync(), 100m, 10, ServiceType.Interno, 2m, 3m);
        context.Services.Add(service);
        await context.SaveChangesAsync();
        var controller = new ServicesController(context).WithUser("Comercial");

        var result = await controller.Update(service.Id, new UpdateServiceRequest
        {
            Price = 250m,
            FinancialPrice = 250m,
            CommercialPrice = 250m,
            CommercialWeight = 100m,
            DeadlineDays = 99,
            EngineerHours = 50m,
            Type = ServiceType.Externo
        });

        Assert.IsType<OkObjectResult>(result.Result);
        var saved = await context.Services.SingleAsync();
        Assert.Equal(250m, saved.Price);
        Assert.Equal(10, saved.DeadlineDays);
        Assert.Equal(2m, saved.EngineerHours);
        Assert.Equal(ServiceType.Interno, saved.Type);
    }

    [Fact]
    public async Task Engenheiro_altera_campos_operacionais_mas_nao_o_preco()
    {
        var (context, equipment) = await SeedAsync();
        var service = new ServiceModel(equipment.Id, await context.Technologies.SingleAsync(), 100m, 10, ServiceType.Interno, 2m, 3m);
        context.Services.Add(service);
        await context.SaveChangesAsync();
        var controller = new ServicesController(context).WithUser("Engenheiro");

        await controller.Update(service.Id, new UpdateServiceRequest
        {
            Price = 1m,
            DeadlineDays = 20,
            EngineerHours = 8m,
            TechnicianHours = 1m,
            Type = ServiceType.Interno
        });

        var saved = await context.Services.SingleAsync();
        Assert.Equal(100m, saved.Price);
        Assert.Equal(20, saved.DeadlineDays);
        Assert.Equal(8m, saved.EngineerHours);
    }

    [Fact]
    public async Task Equipamento_sem_alteracao_e_reutilizado()
    {
        var (context, equipment) = await SeedAsync();
        var controller = new ServicesController(context).WithUser("Engenheiro");
        var request = Request(equipment, ServiceType.Interno);
        request.Equipment = Payload(equipment);

        var dto = Created(await controller.Create(request));

        Assert.Equal(equipment.Id, dto.EquipmentId);
        Assert.Equal(1, await context.Equipments.CountAsync());
    }

    [Fact]
    public async Task Alterar_equipamento_no_servico_cria_nova_instancia()
    {
        var (context, equipment) = await SeedAsync();
        var controller = new ServicesController(context).WithUser("Engenheiro");
        var request = Request(equipment, ServiceType.Interno);
        request.Equipment = Payload(equipment);
        request.Equipment.IsAccredited = true;
        request.Equipment.Technologies[0].Scope = "<p>Escopo novo</p>";

        var dto = Created(await controller.Create(request));

        Assert.NotEqual(equipment.Id, dto.EquipmentId);
        Assert.True(dto.IsAccredited);
        Assert.Equal(2, await context.Equipments.CountAsync());
        var original = await context.Equipments.Include(e => e.Technologies).SingleAsync(e => e.Id == equipment.Id);
        Assert.False(original.IsAccredited);
        Assert.Equal("<p>Escopo Wi-Fi</p>", original.Technologies.Single().Description);
        var copy = await context.Equipments.SingleAsync(e => e.Id == dto.EquipmentId);
        Assert.Equal(equipment.Id, copy.SourceEquipmentId);
    }

    [Fact]
    public async Task Tecnologia_do_servico_precisa_estar_no_equipamento()
    {
        var (context, equipment) = await SeedAsync();
        var controller = new ServicesController(context).WithUser("Engenheiro");
        var request = Request(equipment, ServiceType.Interno);
        request.TechnologyId = null;
        request.TechnologyName = "Bluetooth";

        Assert.Equal(400, StatusOf(await controller.Create(request)));
    }

    [Fact]
    public async Task Nova_tecnologia_digitada_e_salva_no_catalogo()
    {
        var (context, equipment) = await SeedAsync();
        var controller = new ServicesController(context).WithUser("Engenheiro");
        var request = Request(equipment, ServiceType.Interno);
        request.Equipment = Payload(equipment);
        request.Equipment.Technologies.Add(new EquipmentTechnologyRequest { Name = "Bluetooth", Scope = "BLE" });
        request.TechnologyId = null;
        request.TechnologyName = "bluetooth";

        var dto = Created(await controller.Create(request));

        Assert.Equal("Bluetooth", dto.TechnologyName);
        Assert.Equal(2, await context.Technologies.CountAsync());
    }

    [Fact]
    public async Task Previa_do_selo_vem_do_equipamento_acreditado()
    {
        var (context, equipment) = await SeedAsync(accredited: true);
        var service = new ServiceModel(equipment.Id, await context.Technologies.SingleAsync(), 100m, 10, ServiceType.Interno);
        context.Services.Add(service);
        await context.SaveChangesAsync();
        var controller = new ServicesController(context).WithUser("Comercial");

        var ok = Assert.IsType<OkObjectResult>((await controller.NatelPreview([service.Id])).Result);
        var dto = Assert.IsType<NatelSealDto>(ok.Value);
        Assert.True(dto.HasSeal);
        Assert.Equal(ServiceClassification.Acreditado, dto.Classification);
    }

    [Fact]
    public void BasePrice_ComesOnlyFromRoleHours()
    {
        var service = TestData.Service(TestData.Equipment(), price: 1500m);
        Assert.Equal(0m, service.BasePrice);

        service.UpdateLegacyPrice(2000m);
        Assert.Equal(0m, service.BasePrice);
        Assert.Equal(2000m, service.Price);

        service.ReplaceRoleHours(new[] { ("Engenheiro", 2m, 100m) });
        Assert.Equal(200m, service.BasePrice);
    }
}
