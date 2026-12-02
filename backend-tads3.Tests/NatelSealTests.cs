namespace BackendTests;

using Models;
using Models.Enums;
using Services;
using Xunit;

/// <summary>Selo Anatel: vem do campo "acreditado" do equipamento.</summary>
public class NatelSealTests
{
    [Fact]
    public void Equipamento_acreditado_da_selo_a_proposta()
    {
        var proposal = TestData.Proposal();
        proposal.AddItem(TestData.Item(proposal, 0, accredited: true));

        Assert.Equal(ServiceClassification.Acreditado, proposal.NatelClassification);
        Assert.True(proposal.HasNatelSeal);
    }

    [Fact]
    public void Equipamento_nao_acreditado_nao_da_selo()
    {
        var proposal = TestData.Proposal();
        proposal.AddItem(TestData.Item(proposal, 0, accredited: false));

        Assert.Null(proposal.NatelClassification);
        Assert.False(proposal.HasNatelSeal);
    }

    [Fact]
    public void Acreditado_e_nao_acreditado_podem_ficar_na_mesma_proposta()
    {
        var proposal = TestData.Proposal();
        proposal.AddItem(TestData.Item(proposal, 0, accredited: false));
        proposal.AddItem(TestData.Item(proposal, 1, accredited: true));

        Assert.Equal(2, proposal.Items.Count);
        Assert.Equal(ServiceClassification.Acreditado, proposal.NatelClassification);
        Assert.Null(proposal.Items.First(i => i.Order == 0).Services.First().Classification);
    }

    [Fact]
    public void Servicos_de_equipamento_acreditado_sao_marcados_como_acreditados()
    {
        var proposal = TestData.Proposal();
        var item = TestData.Item(proposal, 0, accredited: true, services: 2);

        Assert.All(item.Services, s => Assert.Equal(ServiceClassification.Acreditado, s.Classification));
    }

    [Fact]
    public void Selo_anatel_entra_automaticamente_nos_entregaveis()
    {
        var proposal = TestData.Proposal();
        proposal.AddItem(TestData.Item(proposal, 0, accredited: true));
        proposal.ApplyDetails(Details([DeliverableType.CertificadoEnsaio]));

        Assert.Contains(DeliverableType.SeloAnatel, proposal.Deliverables);
        Assert.Contains(DeliverableType.CertificadoEnsaio, proposal.Deliverables);
    }

    [Fact]
    public void Selo_anatel_sai_dos_entregaveis_sem_equipamento_acreditado()
    {
        var proposal = TestData.Proposal();
        proposal.AddItem(TestData.Item(proposal, 0, accredited: false));
        proposal.ApplyDetails(Details([DeliverableType.SeloAnatel, DeliverableType.CertificadoCalibracao]));

        Assert.DoesNotContain(DeliverableType.SeloAnatel, proposal.Deliverables);
        Assert.Contains(DeliverableType.CertificadoCalibracao, proposal.Deliverables);
    }

    [Fact]
    public void Modelo_do_selo_anatel_e_preenchido()
    {
        var dto = NatelMapper.ToDto(ServiceClassification.Acreditado);

        Assert.True(dto.HasSeal);
        Assert.Equal("Acreditado", dto.Label);
        Assert.Equal("Selo Anatel — Equipamento Acreditado", dto.Template!.Title);
    }

    [Fact]
    public void Sem_classificacao_nao_ha_modelo()
    {
        var dto = NatelMapper.ToDto(null);

        Assert.False(dto.HasSeal);
        Assert.Null(dto.Classification);
        Assert.Equal(string.Empty, dto.Label);
        Assert.Null(dto.Template);
    }

    [Fact]
    public void Mapper_da_proposta_expoe_o_selo()
    {
        var proposal = TestData.Proposal();
        proposal.AddItem(TestData.Item(proposal, 0, accredited: true));

        var dto = ProposalMapper.ToDto(proposal, TestData.User("Engenheiro"));

        Assert.True(dto.Natel.HasSeal);
        Assert.Equal(ServiceClassification.Acreditado, dto.Natel.Classification);
        Assert.Equal(ServiceClassification.Acreditado, dto.Items[0].Services[0].Classification);
    }

    [Fact]
    public void Servico_e_identificado_por_tipo_tecnologia_e_equipamento()
    {
        var proposal = TestData.Proposal();
        var item = TestData.Item(proposal, 0);

        Assert.Equal("Ensaio de Tecnologia — Equipamento", item.Services.First().Description);
        Assert.Equal(2m, item.EngineerHours);
        Assert.Equal(3m, item.TechnicianHours);
    }

    private static ProposalDetails Details(IReadOnlyCollection<DeliverableType> deliverables) => new(
        null, string.Empty, null, ProposalLanguage.Portugues, ProposalLanguage.Portugues, null,
        deliverables, DiscountType.Percentual, 0m, PaymentMethod.AVista, null, null, string.Empty);
}
