namespace Models;

using Models.Enums;

public sealed record ProposalCertificationBodySnapshot(
    Guid Id,
    string Name,
    CertificationBodyType Type,
    string ContactName,
    string ContactEmail,
    string ContactPhone,
    string Reference);

/// <summary>Dados da proposta que não são itens: solicitação, entrega e condições comerciais.</summary>
public sealed record ProposalDetails(
    Guid? LaboratoryId,
    string LaboratoryName,
    DateOnly? RequestedAt,
    ProposalLanguage Language,
    ProposalLanguage ResultLanguage,
    ProposalCertificationBodySnapshot? CertificationBody,
    IReadOnlyCollection<DeliverableType> Deliverables,
    DiscountType DiscountType,
    decimal DiscountValue,
    PaymentMethod PaymentMethod,
    int? Installments,
    string? PaymentNotes,
    string ClientDefaultPaymentTerms);
