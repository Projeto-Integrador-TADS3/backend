namespace Models;

/// <summary>Textos-base padrão do documento. O Admin pode editar tudo em "Modelo da proposta".</summary>
public static class ProposalDocumentDefaults
{
    public const int ValidityDays = 30;

    public static readonly DocumentTexts Texts = new(
        new DocumentTextSet(
            Intro:
                "A {emissor} agradece a oportunidade de apresentar esta proposta técnica e comercial à {cliente}. " +
                "Os serviços descritos a seguir serão executados por profissionais qualificados, conforme os procedimentos técnicos aplicáveis e a regulamentação vigente.",
            AnatelNotice:
                "Homologação Anatel: a emissão do certificado e do selo depende da conformidade do produto com os requisitos de avaliação aplicáveis e da entrega da documentação exigida. " +
                "Se o produto não atender a esses requisitos, o certificado e o selo não serão emitidos, e os serviços já executados serão cobrados normalmente.",
            Closing:
                "Ficamos à disposição para esclarecer qualquer dúvida. Para aprovar esta proposta, responda pelo link recebido ou assine o aceite ao final deste documento.",
            Clauses: new DocumentClause[]
            {
                new("validity", "Validade da proposta", "{validade_dias} dias corridos a partir da data de emissão, ou seja, até {validade}.", true, true),
                new("lead-time", "Prazo de execução", "Contado a partir da aprovação desta proposta e da liberação de acesso aos equipamentos e ao local, conforme o prazo indicado em cada serviço.", false, true),
                new("prices", "Valores", "Os valores estão em reais (R$) e consideram o escopo e as quantidades descritos nesta proposta. Mudanças de escopo, de quantidade ou nas condições do local podem levar à revisão dos valores.", true, true),
                new("site-access", "Acesso ao local", "O cliente deve garantir o acesso seguro aos equipamentos e ao local, com o acompanhamento de um responsável durante a execução dos serviços.", false, true),
                new("travel", "Deslocamento e hospedagem", "Despesas de deslocamento, hospedagem e alimentação da equipe técnica, quando necessárias, não estão incluídas, salvo se indicadas nesta proposta.", false, true),
                new("extra-services", "Serviços adicionais", "Serviços, peças ou materiais não previstos nesta proposta e identificados durante a inspeção ou a manutenção serão informados ao cliente e executados somente após aprovação por escrito.", false, true),
                new("report", "Relatório técnico", "Ao final será emitido relatório técnico (ou certificado, quando aplicável) com os resultados e as recomendações, referente somente aos itens e às condições verificados na data da execução.", false, true)
            }),
        new DocumentTextSet(
            Intro:
                "{emissor} thanks you for the opportunity to present this technical and commercial proposal to {cliente}. " +
                "The services described below will be carried out by qualified professionals, according to the applicable technical procedures and current regulations.",
            AnatelNotice:
                "Anatel homologation: issuing the certificate and the seal depends on the product complying with the applicable assessment requirements and on delivery of the required documentation. " +
                "If the product does not meet these requirements, the certificate and the seal will not be issued, and the services already performed will be charged as usual.",
            Closing:
                "We remain at your disposal for any questions. To approve this proposal, reply through the link you received or sign the acceptance at the end of this document.",
            Clauses: new DocumentClause[]
            {
                new("validity", "Proposal validity", "{validade_dias} calendar days from the issue date, that is, until {validade}.", true, true),
                new("lead-time", "Lead time", "Counted from approval of this proposal and release of access to the equipment and the site, as stated for each service.", false, true),
                new("prices", "Prices", "Prices are in Brazilian reais (BRL) and consider the scope and quantities described in this proposal. Changes in scope, quantities or site conditions may lead to a revision of the prices.", true, true),
                new("site-access", "Site access", "The customer must ensure safe access to the equipment and the site, with a responsible person present during the services.", false, true),
                new("travel", "Travel and lodging", "Travel, lodging and meal expenses of the technical team, when required, are not included unless stated in this proposal.", false, true),
                new("extra-services", "Additional services", "Services, parts or materials not covered by this proposal and identified during the inspection or maintenance will be reported to the customer and carried out only after written approval.", false, true),
                new("report", "Technical report", "A technical report (or certificate, when applicable) with the results and recommendations will be issued at the end, referring only to the items and conditions verified on the date of execution.", false, true)
            }));
}
