namespace BackendTests;

using System.Text.Json;
using Controllers;
using DTOs;
using Microsoft.AspNetCore.Mvc;
using Models;
using Xunit;

public class DashboardControllerTests
{
    private static async Task<Data.AppDbContext> SeedAsync()
    {
        var context = TestData.NewContext();
        var company = new CompanyModel("Cliente", "11.222.333/0001-81", "Rua A, 1");
        var user = new UserModel("Comercial", "comercial@teste.com", "529.982.247-25", "hash", Models.Enums.UserRole.Comercial);
        context.Companies.Add(company);
        context.Users.Add(user);
        var september = TestData.Proposal(company.Id, user.Id);
        var october = TestData.Proposal(company.Id, user.Id);
        typeof(BaseModel).GetProperty(nameof(BaseModel.CreatedAt))!.SetValue(september, new DateTime(2026, 9, 15, 12, 0, 0, DateTimeKind.Utc));
        typeof(BaseModel).GetProperty(nameof(BaseModel.CreatedAt))!.SetValue(october, new DateTime(2026, 10, 15, 12, 0, 0, DateTimeKind.Utc));
        context.Proposals.AddRange(september, october);
        await context.SaveChangesAsync();
        return context;
    }

    [Fact]
    public async Task Filtro_por_mes_e_ano_retorna_so_o_periodo()
    {
        var controller = new DashboardController(await SeedAsync()).WithUser("Comercial");

        var result = await controller.GetSummary(9, 2026);

        var summary = Assert.IsType<DashboardSummaryDto>(Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(1, summary.TotalProposals);
    }

    [Fact]
    public async Task Sem_filtro_retorna_o_total_geral()
    {
        var controller = new DashboardController(await SeedAsync()).WithUser("Comercial");

        var result = await controller.GetSummary(null, null);

        var summary = Assert.IsType<DashboardSummaryDto>(Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(2, summary.TotalProposals);
    }

    [Fact]
    public void Resposta_nao_tem_metricas_removidas()
    {
        var json = JsonSerializer.Serialize(new DashboardSummaryDto());

        Assert.DoesNotContain("\"TotalEquipments\"", json);
        Assert.DoesNotContain("\"ActiveEquipments\"", json);
        Assert.DoesNotContain("\"ExternalServices\"", json);
        Assert.Contains("\"EquipmentsByManufacturer\"", json);
        Assert.Contains("\"InternalServices\"", json);
        Assert.Contains("\"TotalServices\"", json);
    }
}
