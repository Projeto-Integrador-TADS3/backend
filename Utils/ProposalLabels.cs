namespace Utils;

using Models.Enums;

public static class ProposalLabels
{
    public static string Status(ProposalStatus status) => status switch
    {
        ProposalStatus.Emitida => "Emitida",
        ProposalStatus.Aprovada => "Aprovada",
        ProposalStatus.Reprovada => "Reprovada",
        _ => status.ToString()
    };

    public static string Stage(ProposalStage stage) => stage switch
    {
        ProposalStage.EmAnalise => "Em análise",
        ProposalStage.AguardandoCliente => "Aguardando cliente",
        ProposalStage.EmExecucao => "Em execução",
        ProposalStage.Concluida => "Concluída",
        _ => stage.ToString()
    };

    public static string Deliverable(DeliverableType deliverable) => deliverable switch
    {
        DeliverableType.CertificadoCalibracao => "Certificado de calibração",
        DeliverableType.CertificadoEnsaio => "Certificado de ensaio",
        DeliverableType.SeloAnatel => "Selo Anatel",
        DeliverableType.CertificadoAnatel => "Certificado Anatel",
        DeliverableType.SeloInmetro => "Selo Inmetro",
        _ => deliverable.ToString()
    };
}
