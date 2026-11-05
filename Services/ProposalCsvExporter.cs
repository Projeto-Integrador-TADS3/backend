namespace Services;

using System.Globalization;
using System.Text;
using Models;
using Queries;
using Utils;

/// <summary>
/// CSV da listagem de propostas para o Excel pt-BR: separador ";", datas dd/MM/yyyy,
/// decimais com vírgula e UTF-8 com BOM. A coluna de valor só existe se includePrices.
/// </summary>
public static class ProposalCsvExporter
{
    private static readonly CultureInfo PtBr = new("pt-BR");

    private static readonly string[] Columns =
    [
        "Código", "Revisão", "Cliente", "Nome fantasia", "CNPJ", "Cidade", "UF", "Contato", "Responsável",
        "Status", "Etapa", "Emissão", "Aprovação", "Decisão", "Entrega prevista", "Itens", "Qtd. equipamentos",
        "Qtd. amostras", "Horas engenheiro", "Horas técnico", "Prazo (dias)"
    ];

    public static byte[] Build(IEnumerable<ProposalRow> rows, bool includePrices)
    {
        var csv = new StringBuilder();
        csv.AppendLine(string.Join(';', includePrices ? [.. Columns, "Valor total"] : Columns));

        foreach (var r in rows)
        {
            var cells = new List<object?>
            {
                r.Code, ProposalModel.FormatRevision(r.Revision), r.ClientName, r.ClientTradeName, r.ClientCnpj,
                r.ClientCity, r.ClientState, r.ContactName, r.UserName,
                ProposalLabels.Status(r.Status), ProposalLabels.Stage(r.Stage),
                r.CreatedAt, r.ApprovedAt, r.DecidedAt, r.ExpectedDeliveryAt, r.ItemsCount,
                r.TotalEquipmentQuantity, r.TotalSampleQuantity, r.EngineerHours, r.TechnicianHours, r.MaxDeadlineDays
            };
            if (includePrices)
            {
                cells.Add(r.TotalPrice);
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
            decimal m => m.ToString("0.00", PtBr),
            _ => value.ToString() ?? string.Empty
        };

        return text.Contains(';') || text.Contains('"') || text.Contains('\n')
            ? $"\"{text.Replace("\"", "\"\"")}\""
            : text;
    }
}
