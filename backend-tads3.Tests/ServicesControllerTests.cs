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
    private static async Task<(Data.AppDbContext Context, EquipmentModel Equipment)> SeedAsync()
    {
        var context = TestData.NewContext();
        var analysis = new CriticalAnalysisModel("Análise", "Conteúdo");
        var equipment = new EquipmentModel("Equipamento", Guid.NewGuid(), "Modelo", "Requisito", null, analysis.Id);
        context.CriticalAnalyses.Add(analysis);
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();
        return (context, equipment);
    }

    private static CreateServiceRequest Request(Guid equipmentId, ServiceType type, decimal price = 150m) => new()
    {
        EquipmentId = equipmentId,
        Description = $"Serviço {type} {Guid.NewGuid():N}",
        Price = price,
        DeadlineDays = 10,
        Type = type
    };

    private static int? StatusOf(ActionResult<ServiceDto> result) => result.Result switch
    {
        ObjectResult o => o.StatusCode,
        StatusCodeResult s => s.StatusCode,
        _ => null
    };

    [Fact]
    public async Task Engenheiro_cria_servico_externo()
    {
        var (context, equipment) = await SeedAsync();
        var controller = new ServicesController(context).WithUser("Engenheiro");

        var result = await controller.Create(Request(equipment.Id, ServiceType.Externo));

        Assert.Equal(201, StatusOf(result));
        Assert.Equal(1, await context.Services.CountAsync(s => s.Type == ServiceType.Externo));
    }

    [Theory]
    [InlineData("Comercial")]
    [InlineData("Admin")]
    public async Task Comercial_e_Admin_nao_criam_servico_externo(string role)
    {
        var (context, equipment) = await SeedAsync();
        var controller = new ServicesController(context).WithUser(role);

        var result = await controller.Create(Request(equipment.Id, ServiceType.Externo));

        var forbidden = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(403, forbidden.StatusCode);
        Assert.Contains("Engenheiro", forbidden.Value!.ToString());
        Assert.Equal(0, await context.Services.CountAsync());
    }

    [Fact]
    public async Task Comercial_cria_servico_interno()
    {
        var (context, equipment) = await SeedAsync();
        var controller = new ServicesController(context).WithUser("Comercial");

        var result = await controller.Create(Request(equipment.Id, ServiceType.Interno));

        Assert.Equal(201, StatusOf(result));
    }

    [Fact]
    public async Task Engenheiro_nao_define_preco_ao_criar_externo()
    {
        var (context, equipment) = await SeedAsync();
        var controller = new ServicesController(context).WithUser("Engenheiro");

        await controller.Create(Request(equipment.Id, ServiceType.Externo, price: 999m));

        var saved = await context.Services.SingleAsync();
        Assert.Equal(0m, saved.Price);
    }

    [Fact]
    public async Task Engenheiro_nao_altera_servico_interno()
    {
        var (context, equipment) = await SeedAsync();
        var service = new ServiceModel(equipment.Id, "Interno", 100m, 5, ServiceType.Interno);
        context.Services.Add(service);
        await context.SaveChangesAsync();
        var controller = new ServicesController(context).WithUser("Engenheiro");

        var result = await controller.Update(service.Id, new UpdateServiceRequest
        {
            Description = "Interno",
            Price = 1m,
            DeadlineDays = 5,
            Type = ServiceType.Interno
        });

        Assert.IsType<ForbidResult>(result.Result);
        Assert.Equal(100m, (await context.Services.SingleAsync()).Price);
    }

    [Fact]
    public async Task Classificacao_natel_e_salva_e_mantida_quando_omitida_no_update()
    {
        var (context, equipment) = await SeedAsync();
        var controller = new ServicesController(context).WithUser("Comercial");
        var request = Request(equipment.Id, ServiceType.Interno);
        request.Classification = ServiceClassification.Acreditado;

        var created = await controller.Create(request);
        var id = ((ServiceDto)((CreatedAtActionResult)created.Result!).Value!).Id;

        await controller.Update(id, new UpdateServiceRequest { Description = "Novo nome", DeadlineDays = 3, Type = ServiceType.Interno });
        Assert.Equal(ServiceClassification.Acreditado, (await context.Services.SingleAsync()).Classification);

        await controller.Update(id, new UpdateServiceRequest { Description = "Novo nome", DeadlineDays = 3, Type = ServiceType.Interno, Classification = null });
        Assert.Null((await context.Services.SingleAsync()).Classification);
    }

    [Fact]
    public async Task Previa_natel_rejeita_mistura_e_preenche_modelo()
    {
        var (context, equipment) = await SeedAsync();
        var a = TestData.Service(equipment, ServiceClassification.Rastreavel, "A");
        var b = TestData.Service(equipment, ServiceClassification.Rastreavel, "B");
        var c = TestData.Service(equipment, ServiceClassification.Acreditado, "C");
        context.Services.AddRange(a, b, c);
        await context.SaveChangesAsync();
        var controller = new ServicesController(context).WithUser("Comercial");

        var ok = Assert.IsType<OkObjectResult>((await controller.NatelPreview([a.Id, b.Id])).Result);
        var dto = Assert.IsType<NatelSealDto>(ok.Value);
        Assert.Equal(ServiceClassification.Rastreavel, dto.Classification);
        Assert.NotNull(dto.Template);

        Assert.IsType<BadRequestObjectResult>((await controller.NatelPreview([a.Id, c.Id])).Result);
    }
}
