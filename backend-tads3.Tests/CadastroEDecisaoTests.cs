namespace BackendTests;

using Models;
using Models.Enums;
using Utils;
using Xunit;

public class DecisaoDaPropostaTests
{
    [Fact]
    public void Proposta_aprovada_nao_pode_ser_reprovada()
    {
        var proposal = TestData.Proposal();
        proposal.MarkAsApproved();

        var ex = Assert.Throws<ArgumentException>(() => proposal.MarkAsRejected());
        Assert.Contains("já foi aprovada", ex.Message);
        Assert.Equal(ProposalStatus.Aprovada, proposal.Status);
        Assert.NotNull(proposal.ApprovedAt);
    }

    [Fact]
    public void Proposta_reprovada_nao_pode_ser_aprovada()
    {
        var proposal = TestData.Proposal();
        proposal.MarkAsRejected();

        Assert.Throws<ArgumentException>(() => proposal.MarkAsApproved());
        Assert.Equal(ProposalStatus.Reprovada, proposal.Status);
    }

    [Fact]
    public void Repetir_a_mesma_decisao_nao_falha()
    {
        var proposal = TestData.Proposal();
        proposal.MarkAsApproved();
        var approvedAt = proposal.ApprovedAt;

        proposal.MarkAsApproved();

        Assert.Equal(approvedAt, proposal.ApprovedAt);
    }

    [Theory]
    [InlineData(ProposalStage.EmExecucao)]
    [InlineData(ProposalStage.Concluida)]
    public void Execucao_e_conclusao_exigem_proposta_aprovada(ProposalStage stage)
    {
        var emitida = TestData.Proposal();
        Assert.Throws<ArgumentException>(() => emitida.UpdateStage(stage));

        var reprovada = TestData.Proposal();
        reprovada.MarkAsRejected();
        Assert.Throws<ArgumentException>(() => reprovada.UpdateStage(stage));

        var aprovada = TestData.Proposal();
        aprovada.MarkAsApproved();
        aprovada.UpdateStage(stage);
        Assert.Equal(stage, aprovada.Stage);
    }

    [Fact]
    public void Etapas_de_analise_continuam_livres_antes_da_decisao()
    {
        var proposal = TestData.Proposal();
        proposal.UpdateStage(ProposalStage.AguardandoCliente);
        Assert.Equal(ProposalStage.AguardandoCliente, proposal.Stage);
    }
}

public class CnpjEContatoTests
{
    [Theory]
    [InlineData("11.222.333/0001-81", "11.222.333/0001-81")]
    [InlineData("11222333000181", "11.222.333/0001-81")]
    [InlineData(" 11.222.333.0001.81 ", "11.222.333/0001-81")]
    public void Cnpj_valido_e_gravado_formatado(string input, string expected) =>
        Assert.Equal(expected, CnpjRules.Normalize(input));

    [Theory]
    [InlineData("123")]
    [InlineData("11111111111111")]
    [InlineData("11.222.333/0001-82")]
    [InlineData("12.345.678/0001-10")]
    public void Cnpj_invalido_e_recusado(string input) =>
        Assert.Throws<ArgumentException>(() => CnpjRules.Normalize(input));

    [Theory]
    [InlineData("nao-e-email")]
    [InlineData("a@b")]
    [InlineData("a b@c.com")]
    public void Contato_com_email_invalido_e_recusado(string email) =>
        Assert.Throws<ArgumentException>(() => new ContactModel(Guid.NewGuid(), "Fulano", email, "11999999999"));

    [Fact]
    public void Contato_com_email_valido_e_aceito()
    {
        var contact = new ContactModel(Guid.NewGuid(), "Fulano", "Fulano@Empresa.com.br", "11999999999");
        Assert.Equal("fulano@empresa.com.br", contact.Email);
    }
}
