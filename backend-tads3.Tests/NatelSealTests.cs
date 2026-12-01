namespace BackendTests;

using Models;
using Models.Enums;
using Services;
using Xunit;

public class NatelSealTests
{
    private static ServiceModel Svc(ServiceClassification? c, string name = "Serviço") =>
        TestData.Service(TestData.Equipment(), c, name);

    [Fact]
    public void Proposta_com_todos_os_itens_rastreaveis_e_aceita()
    {
        var proposal = TestData.Proposal();
        proposal.AddItem(TestData.Item(proposal, 0, Svc(ServiceClassification.Rastreavel, "A"), Svc(ServiceClassification.Rastreavel, "B")));
        proposal.AddItem(TestData.Item(proposal, 1, Svc(ServiceClassification.Rastreavel)));

        Assert.Equal(ServiceClassification.Rastreavel, proposal.NatelClassification);
        Assert.True(proposal.HasNatelSeal);
    }

    [Fact]
    public void Proposta_com_todos_os_itens_acreditados_e_aceita()
    {
        var proposal = TestData.Proposal();
        proposal.AddItem(TestData.Item(proposal, 0, Svc(ServiceClassification.Acreditado)));
        proposal.AddItem(TestData.Item(proposal, 1, Svc(ServiceClassification.Acreditado)));

        Assert.Equal(ServiceClassification.Acreditado, proposal.NatelClassification);
        Assert.True(proposal.HasNatelSeal);
    }

    [Fact]
    public void Itens_mistos_em_itens_diferentes_sao_rejeitados_com_mensagem_clara()
    {
        var proposal = TestData.Proposal();
        proposal.AddItem(TestData.Item(proposal, 0, Svc(ServiceClassification.Rastreavel)));

        var ex = Assert.Throws<ArgumentException>(() =>
            proposal.AddItem(TestData.Item(proposal, 1, Svc(ServiceClassification.Acreditado))));

        Assert.Equal(NatelSeal.MixedClassificationMessage, ex.Message);
        Assert.Single(proposal.Items);
        Assert.Equal(ServiceClassification.Rastreavel, proposal.NatelClassification);
    }

    [Fact]
    public void Itens_mistos_no_mesmo_equipamento_sao_rejeitados()
    {
        var proposal = TestData.Proposal();

        var ex = Assert.Throws<ArgumentException>(() => TestData.Item(
            proposal, 0, Svc(ServiceClassification.Rastreavel, "A"), Svc(ServiceClassification.Acreditado, "B")));

        Assert.Contains("Rastreáveis e Acreditados", ex.Message);
    }

    [Fact]
    public void Servicos_sem_classificacao_nao_dao_selo_nem_bloqueiam()
    {
        var proposal = TestData.Proposal();
        proposal.AddItem(TestData.Item(proposal, 0, Svc(null)));
        Assert.Null(proposal.NatelClassification);
        Assert.False(proposal.HasNatelSeal);

        proposal.AddItem(TestData.Item(proposal, 1, Svc(ServiceClassification.Acreditado)));
        Assert.Equal(ServiceClassification.Acreditado, proposal.NatelClassification);
    }

    [Fact]
    public void Classificacao_do_servico_e_copiada_para_o_item_da_proposta()
    {
        var proposal = TestData.Proposal();
        var item = TestData.Item(proposal, 0, Svc(ServiceClassification.Rastreavel));

        Assert.All(item.Services, s => Assert.Equal(ServiceClassification.Rastreavel, s.Classification));
    }

    [Theory]
    [InlineData(ServiceClassification.Rastreavel, "Rastreável", "Selo NATEL — Serviço Rastreável")]
    [InlineData(ServiceClassification.Acreditado, "Acreditado", "Selo NATEL — Serviço Acreditado")]
    public void Modelo_e_preenchido_conforme_a_classificacao(ServiceClassification classification, string label, string title)
    {
        var dto = NatelMapper.ToDto(classification);

        Assert.True(dto.HasSeal);
        Assert.Equal(classification, dto.Classification);
        Assert.Equal(label, dto.Label);
        Assert.NotNull(dto.Template);
        Assert.Equal(title, dto.Template!.Title);
        Assert.Contains(label.ToLowerInvariant()[..5], dto.Template.Statement.ToLowerInvariant());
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
        proposal.AddItem(TestData.Item(proposal, 0, Svc(ServiceClassification.Acreditado)));

        var dto = ProposalMapper.ToDto(proposal, TestData.User("Engenheiro"));

        Assert.True(dto.Natel.HasSeal);
        Assert.Equal(ServiceClassification.Acreditado, dto.Natel.Classification);
        Assert.Equal(ServiceClassification.Acreditado, dto.Items[0].Services[0].Classification);
    }
}
