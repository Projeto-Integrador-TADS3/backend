namespace Utils;

using Models.Enums;

/// <summary>Rótulos em português usados em painéis, CSV e linha do tempo.</summary>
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
}
