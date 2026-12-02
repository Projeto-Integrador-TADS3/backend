namespace Models;

using Models.Enums;

// Solicitação, entrega e condições comerciais da proposta (campos da planilha legada).
public partial class ProposalModel
{
    public Guid? LaboratoryId { get; private set; }
    public string LaboratoryName { get; private set; } = string.Empty;
    public DateOnly? RequestedAt { get; private set; }
    public ProposalLanguage Language { get; private set; } = ProposalLanguage.Portugues;
    public ProposalLanguage ResultLanguage { get; private set; } = ProposalLanguage.Portugues;

    public Guid? CertificationBodyId { get; private set; }
    public string CertificationBodyName { get; private set; } = string.Empty;
    public CertificationBodyType? CertificationBodyKind { get; private set; }
    public string CertificationBodyContactName { get; private set; } = string.Empty;
    public string CertificationBodyContactEmail { get; private set; } = string.Empty;
    public string CertificationBodyContactPhone { get; private set; } = string.Empty;
    public string CertificationBodyReference { get; private set; } = string.Empty;

    // Entregáveis no formato ",1,3," para permitir filtro com LIKE.
    public string DeliverableCodes { get; private set; } = string.Empty;

    public decimal InternalValue { get; private set; }
    public decimal SubcontractedValue { get; private set; }
    public DiscountType DiscountType { get; private set; } = DiscountType.Percentual;
    public decimal DiscountValue { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal FinalPrice { get; private set; }
    public PaymentMethod? PaymentMethod { get; private set; }
    public int? Installments { get; private set; }
    public string PaymentNotes { get; private set; } = string.Empty;
    public string PaymentTermsText { get; private set; } = string.Empty;

    public IReadOnlyList<DeliverableType> Deliverables => ParseDeliverables(DeliverableCodes);

    public ProposalCertificationBodySnapshot? CertificationBody => CertificationBodyId is { } id
        ? new ProposalCertificationBodySnapshot(
            id,
            CertificationBodyName,
            CertificationBodyKind ?? CertificationBodyType.Outro,
            CertificationBodyContactName,
            CertificationBodyContactEmail,
            CertificationBodyContactPhone,
            CertificationBodyReference)
        : null;

    public int? ResponseDays => ComputeResponseDays(RequestedAt, OriginalIssuedAt);

    public static int? ComputeResponseDays(DateOnly? requestedAt, DateTime originalIssuedAtUtc) =>
        requestedAt is { } requested
            ? Math.Max(0, DateOnly.FromDateTime(Utils.BrazilTime.ToLocal(originalIssuedAtUtc)).DayNumber - requested.DayNumber)
            : null;

    public static string FormatDeliverableCodes(IEnumerable<DeliverableType> deliverables)
    {
        var codes = deliverables.Distinct().OrderBy(d => d).Select(d => ((int)d).ToString()).ToList();
        return codes.Count == 0 ? string.Empty : $",{string.Join(',', codes)},";
    }

    public static IReadOnlyList<DeliverableType> ParseDeliverables(string? codes) =>
        (codes ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(c => int.TryParse(c, out var value) ? value : 0)
            .Where(value => Enum.IsDefined(typeof(DeliverableType), value))
            .Select(value => (DeliverableType)value)
            .ToList();

    /// <summary>Aplica solicitação, entrega e condições comerciais. Chamar depois de adicionar os itens.</summary>
    public void ApplyDetails(ProposalDetails details)
    {
        ArgumentNullException.ThrowIfNull(details);

        if (!Enum.IsDefined(details.Language) || !Enum.IsDefined(details.ResultLanguage))
        {
            throw new ArgumentException("Idioma inválido.");
        }

        if (details.RequestedAt is { } requested && requested > DateOnly.FromDateTime(Utils.BrazilTime.Today))
        {
            throw new ArgumentException("A data da solicitação não pode ser futura.");
        }

        if (details.Deliverables.Any(d => !Enum.IsDefined(d)))
        {
            throw new ArgumentException("Entregável inválido.");
        }

        LaboratoryId = details.LaboratoryId;
        LaboratoryName = details.LaboratoryId.HasValue ? TextRules.Limit(details.LaboratoryName, 120, "Laboratório") : string.Empty;
        RequestedAt = details.RequestedAt;
        Language = details.Language;
        ResultLanguage = details.ResultLanguage;
        DeliverableCodes = FormatDeliverableCodes(WithAutomaticSeal(details.Deliverables));
        ApplyCertificationBody(details.CertificationBody);
        ApplyDiscount(details.DiscountType, details.DiscountValue);
        ApplyPayment(details.PaymentMethod, details.Installments, details.PaymentNotes, details.ClientDefaultPaymentTerms);
        RecalculateTotals();
    }

    /// <summary>O selo Anatel é automático: entra quando há equipamento acreditado e sai quando não há.</summary>
    private IEnumerable<DeliverableType> WithAutomaticSeal(IEnumerable<DeliverableType> deliverables)
    {
        var withoutSeal = deliverables.Where(d => d != DeliverableType.SeloAnatel).Distinct();
        return NatelClassification == ServiceClassification.Acreditado
            ? withoutSeal.Append(DeliverableType.SeloAnatel)
            : withoutSeal;
    }

    public static string BuildPaymentTermsText(PaymentMethod method, int? installments, string? notes, string? clientDefaultTerms)
    {
        var text = method switch
        {
            Enums.PaymentMethod.ConformeCadastro when !string.IsNullOrWhiteSpace(clientDefaultTerms) => clientDefaultTerms.Trim(),
            Enums.PaymentMethod.ConformeCadastro => throw new ArgumentException(
                "O cliente não tem condição de pagamento padrão no cadastro. Escolha à vista ou parcelado, ou preencha a condição no cadastro do cliente."),
            Enums.PaymentMethod.AVista => "À vista",
            Enums.PaymentMethod.Parcelado when installments is >= 2 and <= 24 => $"Parcelado em {installments} vezes",
            Enums.PaymentMethod.Parcelado => throw new ArgumentException("Informe o número de parcelas (de 2 a 24)."),
            _ => throw new ArgumentException("Forma de pagamento inválida.")
        };

        var cleanNotes = (notes ?? string.Empty).Trim();
        return cleanNotes.Length == 0 ? text : $"{text} · {cleanNotes}";
    }

    private void ApplyCertificationBody(ProposalCertificationBodySnapshot? body)
    {
        if (body == null)
        {
            CertificationBodyId = null;
            CertificationBodyName = string.Empty;
            CertificationBodyKind = null;
            CertificationBodyContactName = string.Empty;
            CertificationBodyContactEmail = string.Empty;
            CertificationBodyContactPhone = string.Empty;
            CertificationBodyReference = string.Empty;
            return;
        }

        CertificationBodyId = body.Id;
        CertificationBodyName = TextRules.Limit(body.Name, 120, "Organismo");
        CertificationBodyKind = body.Type;
        CertificationBodyContactName = TextRules.Limit(body.ContactName, 120, "Contato do organismo");
        CertificationBodyContactEmail = TextRules.Limit(body.ContactEmail, 180, "E-mail do organismo").ToLowerInvariant();
        CertificationBodyContactPhone = TextRules.Limit(body.ContactPhone, 30, "Telefone do organismo");
        CertificationBodyReference = TextRules.Limit(body.Reference, 200, "Referência do organismo");
    }

    private void ApplyDiscount(DiscountType type, decimal value)
    {
        if (!Enum.IsDefined(type))
        {
            throw new ArgumentException("Tipo de desconto inválido.");
        }

        if (value < 0m)
        {
            throw new ArgumentException("O desconto não pode ser negativo.");
        }

        if (type == DiscountType.Percentual && value > 100m)
        {
            throw new ArgumentException("O desconto não pode passar de 100%.");
        }

        if (type == DiscountType.Valor && value > TotalPrice)
        {
            throw new ArgumentException("O desconto não pode ser maior que o valor total da proposta.");
        }

        DiscountType = type;
        DiscountValue = Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }

    private void ApplyPayment(PaymentMethod method, int? installments, string? notes, string clientDefaultTerms)
    {
        var cleanNotes = TextRules.Limit(notes, 300, "Observação de pagamento");
        PaymentTermsText = BuildPaymentTermsText(method, installments, cleanNotes, clientDefaultTerms);
        PaymentMethod = method;
        Installments = method == Enums.PaymentMethod.Parcelado ? installments : null;
        PaymentNotes = cleanNotes;
    }
}
