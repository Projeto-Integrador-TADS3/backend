namespace Services;

using System.Globalization;
using System.Text;
using Models;
using Queries;
using Utils;

public static class ProposalCsvExporter
{
    private static readonly CultureInfo PtBr = new("pt-BR");

    private static readonly string[] Columns =
    [
        "Código", "Revisão", "Cliente", "Nome fantasia", "CNPJ", "Cidade", "UF", "Contato", "Responsável",
        "Status", "Etapa", "Emissão", "Aprovação", "Decisão", "Entrega prevista", "Itens", "Qtd. equipamentos",
        "Qtd. amostras", "Horas engenheiro", "Horas técnico", "Prazo (dias)", "Laboratório", "Data da solicitação",
        "Organismo", "Referência do organismo", "Entregáveis"
    ];

    private static readonly string[] PriceColumns =
    [
        "Valor total", "Valor interno", "Valor subcontratado", "Desconto", "Valor final", "Condição de pagamento"
    ];

    public static byte[] Build(IEnumerable<ProposalRow> rows, bool includePrices)
    {
        var csv = new StringBuilder();
        csv.AppendLine(string.Join(';', includePrices ? [.. Columns, .. PriceColumns] : Columns));

        foreach (var r in rows)
        {
            var cells = new List<object?>
            {
                r.Code, ProposalModel.FormatRevision(r.Revision), r.ClientName, r.ClientTradeName, r.ClientCnpj,
                r.ClientCity, r.ClientState, r.ContactName, r.UserName,
                ProposalLabels.Status(r.Status), ProposalLabels.Stage(r.Stage),
                r.CreatedAt, r.ApprovedAt, r.DecidedAt, r.ExpectedDeliveryAt, r.ItemsCount,
                r.TotalEquipmentQuantity, r.TotalSampleQuantity, r.EngineerHours, r.TechnicianHours, r.MaxDeadlineDays,
                r.LaboratoryName, r.RequestedAt, r.CertificationBodyName, r.CertificationBodyReference,
                string.Join(", ", ProposalModel.ParseDeliverables(r.DeliverableCodes).Select(ProposalLabels.Deliverable))
            };
            if (includePrices)
            {
                cells.AddRange([r.TotalPrice, r.InternalValue, r.SubcontractedValue, r.DiscountAmount, r.FinalPrice, r.PaymentTermsText]);
            }

            csv.AppendLine(string.Join(';', cells.Select(Cell)));
        }

        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(csv.ToString())];
    }

    private static string Cell(object? value)
    {
        var text = value switch
        {
            null => string.Empty,
            DateTime d => BrazilTime.ToLocal(d).ToString("dd/MM/yyyy", PtBr),
            DateOnly d => d.ToString("dd/MM/yyyy", PtBr),
            decimal m => m.ToString("0.00", PtBr),
            _ => value.ToString() ?? string.Empty
        };

        return text.Contains(';') || text.Contains('"') || text.Contains('\n')
            ? $"\"{text.Replace("\"", "\"\"")}\""
            : text;
    }
}
