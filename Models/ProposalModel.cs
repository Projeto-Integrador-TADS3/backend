namespace Models;

using Models.Enums;

public record ProposalClientSnapshot(
    string Name,
    string TradeName,
    string Cnpj,
    string StateRegistration,
    string MunicipalRegistration,
    string Email,
    string Phone,
    string FullAddress,
    string City,
    string State,
    int ClientVersion,
    Guid? ContactId,
    string ContactName,
    string ContactEmail,
    string ContactPhone,
    string ContactRole)
{
    public static ProposalClientSnapshot FromCompany(CompanyModel company, ContactModel? contact)
    {
        ArgumentNullException.ThrowIfNull(company);
        return new ProposalClientSnapshot(
            company.Name,
            company.TradeName,
            company.Cnpj,
            company.StateRegistration,
            company.MunicipalRegistration,
            company.EffectiveEmail,
            company.EffectivePhone,
            company.FullAddress,
            company.City,
            company.State,
            company.Version,
            contact?.Id,
            contact?.Name ?? string.Empty,
            contact?.Email ?? string.Empty,
            contact?.Phone ?? string.Empty,
            contact?.Role ?? string.Empty);
    }
}

public partial class ProposalModel : BaseModel
{
    public Guid CompanyId { get; private set; }
    public CompanyModel? Company { get; private set; }
    public Guid UserId { get; private set; }
    public UserModel? User { get; private set; }
    public ProposalStatus Status { get; private set; }
    public ProposalStage Stage { get; private set; }
    public decimal TotalPrice { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public DateTime? ApprovedAt { get; private set; }
    public DateTime? DecidedAt { get; private set; }
    public int MaxDeadlineDays { get; private set; }
    public DateTime? ExpectedDeliveryAt { get; private set; }
    /// <summary>Emissão da Rev.00; as revisões herdam. Base do tempo de resposta.</summary>
    public DateTime OriginalIssuedAt { get; private set; }
    public string Notes { get; private set; } = string.Empty;

    public int Revision { get; private set; }
    public Guid? PreviousRevisionId { get; private set; }
    public Guid? SupersededByProposalId { get; private set; }
    public DateTime? SupersededAt { get; private set; }
    public string RevisionReason { get; private set; } = string.Empty;

    public string ClientName { get; private set; } = string.Empty;
    public string ClientTradeName { get; private set; } = string.Empty;
    public string ClientCnpj { get; private set; } = string.Empty;
    public string ClientStateRegistration { get; private set; } = string.Empty;
    public string ClientMunicipalRegistration { get; private set; } = string.Empty;
    public string ClientEmail { get; private set; } = string.Empty;
    public string ClientPhone { get; private set; } = string.Empty;
    public string ClientFullAddress { get; private set; } = string.Empty;
    public string ClientCity { get; private set; } = string.Empty;
    public string ClientState { get; private set; } = string.Empty;
    public int ClientVersion { get; private set; }
    public Guid? ContactId { get; private set; }
    public string ContactName { get; private set; } = string.Empty;
    public string ContactEmail { get; private set; } = string.Empty;
    public string ContactPhone { get; private set; } = string.Empty;
    public string ContactRole { get; private set; } = string.Empty;

    /// <summary>Classificação NATEL comum a todos os serviços classificados da proposta. Null = sem selo.</summary>
    public ServiceClassification? NatelClassification { get; private set; }
    public bool HasNatelSeal => NatelClassification.HasValue;

    public int TotalEquipmentQuantity { get; private set; }
    public int TotalSampleQuantity { get; private set; }

    public ICollection<ProposalItemModel> Items { get; private set; } = new List<ProposalItemModel>();
    public ICollection<ProposalServiceModel> ProposalServices { get; private set; } = new List<ProposalServiceModel>();
    public ICollection<ProposalEventModel> Events { get; private set; } = new List<ProposalEventModel>();

    public bool IsCurrentRevision => SupersededByProposalId == null;

    public string DisplayCode => FormatDisplayCode(Code, Revision);

    public static string FormatDisplayCode(string code, int revision) => $"{code} {FormatRevision(revision)}";

    public static string FormatRevision(int revision) => $"Rev.{revision:00}";

    public ProposalModel(
        Guid companyId,
        Guid userId,
        string code,
        ProposalClientSnapshot client,
        string? notes,
        int revision = 0,
        Guid? previousRevisionId = null,
        string? revisionReason = null,
        DateTime? originalIssuedAt = null)
    {
        SetCompanyId(companyId);
        SetUserId(userId);
        SetCode(code);
        ApplyClientSnapshot(client);
        if (revision < 0)
        {
            throw new ArgumentException("Revisão inválida.");
        }

        Revision = revision;
        PreviousRevisionId = previousRevisionId;
        RevisionReason = (revisionReason ?? string.Empty).Trim();
        Notes = (notes ?? string.Empty).Trim();
        Status = ProposalStatus.Emitida;
        Stage = ProposalStage.EmAnalise;
        TotalPrice = 0m;
        OriginalIssuedAt = originalIssuedAt ?? CreatedAt;
    }

    private ProposalModel()
    {
    }

    public void AddItem(ProposalItemModel item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.ProposalId != Id)
        {
            throw new ArgumentException("Item não pertence a esta proposta.");
        }

        if (Items.Any(x => x.EquipmentId == item.EquipmentId && x.TechnologyId == item.TechnologyId))
        {
            throw new ArgumentException(
                $"O equipamento {item.EquipmentName} já foi adicionado com a tecnologia {item.TechnologyName}. Ajuste a quantidade do item existente.");
        }

        NatelSeal.Resolve(Items.SelectMany(x => x.Services).Concat(item.Services).Select(s => s.Classification));

        Items.Add(item);
        foreach (var service in item.Services)
        {
            ProposalServices.Add(service);
        }

        RecalculateTotals();
    }

    public void RecalculateTotals()
    {
        TotalPrice = Items.Sum(x => x.Subtotal);
        TotalEquipmentQuantity = Items.Sum(x => x.EquipmentQuantity);
        TotalSampleQuantity = Items.Sum(x => x.SampleQuantity);
        MaxDeadlineDays = Items.SelectMany(x => x.Services).Select(s => s.DeadlineDays).DefaultIfEmpty(0).Max();

        var lines = Items.SelectMany(x => x.Services).ToList();
        NatelClassification = NatelSeal.Resolve(lines.Select(s => s.Classification));
        InternalValue = lines.Where(s => s.Type == ServiceType.Interno).Sum(s => s.LineTotal);
        SubcontractedValue = lines.Where(s => s.Type == ServiceType.Externo).Sum(s => s.LineTotal);
        DiscountAmount = DiscountType == DiscountType.Percentual
            ? Math.Round(TotalPrice * DiscountValue / 100m, 2, MidpointRounding.AwayFromZero)
            : Math.Min(DiscountValue, TotalPrice);
        FinalPrice = TotalPrice - DiscountAmount;
        Touch();
    }

    public void AddEvent(ProposalEventType type, string? fromValue, string? toValue, Guid? userId, string? userName)
    {
        Events.Add(new ProposalEventModel(Id, type, fromValue, toValue, userId, userName));
    }

    public void MarkSuperseded(Guid newRevisionId)
    {
        EnsureCurrentRevision();
        SupersededByProposalId = newRevisionId;
        SupersededAt = DateTime.UtcNow;
        Touch();
    }

    public void EnsureCurrentRevision()
    {
        if (!IsCurrentRevision)
        {
            throw new Utils.DomainException("Esta revisão foi substituída. Use a revisão atual da proposta.");
        }
    }

    public void UpdateStatus(ProposalStatus status, Guid? userId = null, string? userName = null)
    {
        if (!Enum.IsDefined(typeof(ProposalStatus), status))
        {
            throw new ArgumentException("Status de proposta inválido.");
        }

        EnsureCurrentRevision();
        var previous = Status;
        if (previous != ProposalStatus.Emitida && status != previous)
        {
            // Aprovação e reprovação são definitivas: mudar a decisão exigiria refazer prazos, painéis e execução.
            var decided = previous == ProposalStatus.Aprovada ? "aprovada" : "reprovada";
            throw new ArgumentException($"Esta proposta já foi {decided} e a decisão não pode ser alterada.");
        }

        Status = status;
        if (status == ProposalStatus.Aprovada)
        {
            ApprovedAt ??= DateTime.UtcNow;
        }
        else
        {
            ApprovedAt = null;
        }

        if (status == ProposalStatus.Emitida)
        {
            DecidedAt = null;
        }
        else if (previous != status || DecidedAt == null)
        {
            DecidedAt = DateTime.UtcNow;
        }

        ExpectedDeliveryAt = ApprovedAt?.AddDays(MaxDeadlineDays);

        if (previous != status)
        {
            AddEvent(ProposalEventType.StatusChanged, ((int)previous).ToString(), ((int)status).ToString(), userId, userName);
        }

        Touch();
    }

    public void MarkAsApproved(Guid? userId = null, string? userName = null) =>
        UpdateStatus(ProposalStatus.Aprovada, userId, userName);

    public void MarkAsRejected(Guid? userId = null, string? userName = null) =>
        UpdateStatus(ProposalStatus.Reprovada, userId, userName);

    public void UpdateStage(ProposalStage stage, Guid? userId = null, string? userName = null)
    {
        if (!Enum.IsDefined(typeof(ProposalStage), stage))
        {
            throw new ArgumentException("Estágio de proposta inválido.");
        }

        EnsureCurrentRevision();
        if ((stage is ProposalStage.EmExecucao or ProposalStage.Concluida) && Status != ProposalStatus.Aprovada)
        {
            throw new ArgumentException("Só propostas aprovadas podem entrar em execução ou ser concluídas.");
        }

        var previous = Stage;
        Stage = stage;
        if (previous != stage)
        {
            AddEvent(ProposalEventType.StageChanged, ((int)previous).ToString(), ((int)stage).ToString(), userId, userName);
        }

        Touch();
    }

    public void SetCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Código da proposta é obrigatório.");
        }

        Code = code.Trim();
    }

    private void ApplyClientSnapshot(ProposalClientSnapshot client)
    {
        ArgumentNullException.ThrowIfNull(client);
        ClientName = client.Name;
        ClientTradeName = client.TradeName;
        ClientCnpj = client.Cnpj;
        ClientStateRegistration = client.StateRegistration;
        ClientMunicipalRegistration = client.MunicipalRegistration;
        ClientEmail = client.Email;
        ClientPhone = client.Phone;
        ClientFullAddress = client.FullAddress;
        ClientCity = client.City;
        ClientState = client.State;
        ClientVersion = client.ClientVersion;
        ContactId = client.ContactId;
        ContactName = client.ContactName;
        ContactEmail = client.ContactEmail;
        ContactPhone = client.ContactPhone;
        ContactRole = client.ContactRole;
    }

    private void SetCompanyId(Guid companyId)
    {
        if (companyId == Guid.Empty)
        {
            throw new ArgumentException("Cliente é obrigatório.");
        }

        CompanyId = companyId;
    }

    private void SetUserId(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("Usuário é obrigatório.");
        }

        UserId = userId;
    }
}
