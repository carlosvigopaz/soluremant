using soluremant.Domain.Common;

namespace soluremant.Domain.Entities;

public enum CustomerType { Person = 1, Company = 2 }
public enum PaymentBasis { Hour = 1, Day = 2 }
public enum TransportationMode { None = 0, Bus = 1, Taxi = 2, Other = 3 }
public enum OwnershipType { Owned = 1, Rented = 2, Other = 3 }
public enum ToolCostMethod { Hour = 1, Day = 2, Fixed = 3 }
public enum ProjectStatus { Draft = 1, Planned = 2, InProgress = 3, Completed = 4, Cancelled = 5 }
public enum EstimateStatus { Draft = 1, Sent = 2, Accepted = 3, Rejected = 4, Cancelled = 5, Superseded = 6 }
public enum PricingMethod { Markup = 1, TargetMargin = 2 }

public static class Money
{
    public static decimal Currency(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
    public static void GuardNonNegative(decimal value, string name)
    {
        if (value < 0) throw new DomainException($"{name} no puede ser negativo.");
    }
}

public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
}

public sealed class Customer : Entity
{
    private Customer() { }
    public Customer(CustomerType type, string displayName, string? documentNumber, string? email, string? telephone, string? address, string? notes)
    {
        Type = type;
        Update(displayName, documentNumber, email, telephone, address, notes);
    }

    public CustomerType Type { get; private set; }
    public string DisplayName { get; private set; } = "";
    public string? DocumentNumber { get; private set; }
    public string? ContactPerson { get; private set; }
    public string? Email { get; private set; }
    public string? Telephone { get; private set; }
    public string? Address { get; private set; }
    public string? Notes { get; private set; }
    public bool Active { get; private set; } = true;
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; private set; } = DateTimeOffset.UtcNow;

    public void Update(string displayName, string? documentNumber, string? email, string? telephone, string? address, string? notes)
    {
        if (string.IsNullOrWhiteSpace(displayName)) throw new DomainException("El nombre del cliente es obligatorio.");
        DisplayName = displayName.Trim();
        DocumentNumber = string.IsNullOrWhiteSpace(documentNumber) ? null : documentNumber.Trim();
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        Telephone = string.IsNullOrWhiteSpace(telephone) ? null : telephone.Trim();
        Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Deactivate() => Active = false;
}

public sealed class Worker : Entity
{
    private Worker() { }
    public Worker(string name, string specialty, PaymentBasis defaultPaymentBasis, decimal hourlyCost, decimal dailyCost, TransportationMode transportationMode, decimal transportationFare, string? telephone, string? notes)
    {
        Update(name, specialty, defaultPaymentBasis, hourlyCost, dailyCost, transportationMode, transportationFare, telephone, notes);
    }

    public string Name { get; private set; } = "";
    public string Specialty { get; private set; } = "";
    public string? Telephone { get; private set; }
    public PaymentBasis DefaultPaymentBasis { get; private set; }
    public decimal DefaultHourlyCost { get; private set; }
    public decimal DefaultDailyCost { get; private set; }
    public TransportationMode DefaultTransportationMode { get; private set; }
    public decimal DefaultTransportationFare { get; private set; }
    public string? Notes { get; private set; }
    public bool Active { get; private set; } = true;

    public void Update(string name, string specialty, PaymentBasis defaultPaymentBasis, decimal hourlyCost, decimal dailyCost, TransportationMode transportationMode, decimal transportationFare, string? telephone, string? notes)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("El nombre del trabajador es obligatorio.");
        if (string.IsNullOrWhiteSpace(specialty)) throw new DomainException("La especialidad es obligatoria.");
        Money.GuardNonNegative(hourlyCost, nameof(hourlyCost));
        Money.GuardNonNegative(dailyCost, nameof(dailyCost));
        Money.GuardNonNegative(transportationFare, nameof(transportationFare));
        Name = name.Trim();
        Specialty = specialty.Trim();
        DefaultPaymentBasis = defaultPaymentBasis;
        DefaultHourlyCost = hourlyCost;
        DefaultDailyCost = dailyCost;
        DefaultTransportationMode = transportationMode;
        DefaultTransportationFare = transportationFare;
        Telephone = string.IsNullOrWhiteSpace(telephone) ? null : telephone.Trim();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    public void Deactivate() => Active = false;
}

public sealed class Material : Entity
{
    private Material() { }
    public Material(string name, string unitOfMeasure, decimal unitCost, string? description, string? supplier, string? notes)
    {
        Update(name, unitOfMeasure, unitCost, description, supplier, notes);
    }

    public string Name { get; private set; } = "";
    public string? Description { get; private set; }
    public string UnitOfMeasure { get; private set; } = "";
    public decimal DefaultUnitCost { get; private set; }
    public string? PreferredSupplier { get; private set; }
    public string? Notes { get; private set; }
    public bool Active { get; private set; } = true;

    public void Update(string name, string unitOfMeasure, decimal unitCost, string? description, string? supplier, string? notes)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("El nombre del material es obligatorio.");
        if (string.IsNullOrWhiteSpace(unitOfMeasure)) throw new DomainException("La unidad es obligatoria.");
        Money.GuardNonNegative(unitCost, nameof(unitCost));
        Name = name.Trim();
        UnitOfMeasure = unitOfMeasure.Trim();
        DefaultUnitCost = unitCost;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        PreferredSupplier = string.IsNullOrWhiteSpace(supplier) ? null : supplier.Trim();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    public void Deactivate() => Active = false;
}

public sealed class Tool : Entity
{
    private Tool() { }
    public Tool(string name, OwnershipType ownershipType, ToolCostMethod method, decimal hourlyCost, decimal dailyCost, decimal fixedCost, int quantityAvailable, string? description, decimal? purchaseCost, string? notes)
    {
        Update(name, ownershipType, method, hourlyCost, dailyCost, fixedCost, quantityAvailable, description, purchaseCost, notes);
    }

    public string Name { get; private set; } = "";
    public string? Description { get; private set; }
    public OwnershipType OwnershipType { get; private set; }
    public decimal? PurchaseCost { get; private set; }
    public ToolCostMethod DefaultCostMethod { get; private set; }
    public decimal DefaultHourlyCost { get; private set; }
    public decimal DefaultDailyCost { get; private set; }
    public decimal DefaultFixedCost { get; private set; }
    public int QuantityAvailable { get; private set; }
    public bool Active { get; private set; } = true;
    public string? Notes { get; private set; }

    public void Update(string name, OwnershipType ownershipType, ToolCostMethod method, decimal hourlyCost, decimal dailyCost, decimal fixedCost, int quantityAvailable, string? description, decimal? purchaseCost, string? notes)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("El nombre de la herramienta es obligatorio.");
        Money.GuardNonNegative(hourlyCost, nameof(hourlyCost));
        Money.GuardNonNegative(dailyCost, nameof(dailyCost));
        Money.GuardNonNegative(fixedCost, nameof(fixedCost));
        if (purchaseCost is < 0) throw new DomainException("El costo de compra no puede ser negativo.");
        if (quantityAvailable < 0) throw new DomainException("La cantidad disponible no puede ser negativa.");
        Name = name.Trim();
        OwnershipType = ownershipType;
        DefaultCostMethod = method;
        DefaultHourlyCost = hourlyCost;
        DefaultDailyCost = dailyCost;
        DefaultFixedCost = fixedCost;
        QuantityAvailable = quantityAvailable;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        PurchaseCost = purchaseCost;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    public void Deactivate() => Active = false;
}

public sealed class Project : Entity
{
    private Project() { }
    public Project(string projectNumber, string name, Guid customerId, string? description, string? location, DateOnly? startDate, DateOnly? endDate, string? notes, string createdBy)
    {
        ProjectNumber = projectNumber;
        CustomerId = customerId;
        CreatedBy = createdBy;
        Update(name, description, location, startDate, endDate, ProjectStatus.Draft, notes, createdBy);
    }

    public string ProjectNumber { get; private set; } = "";
    public string Name { get; private set; } = "";
    public Guid CustomerId { get; private set; }
    public Customer? Customer { get; private set; }
    public string? Description { get; private set; }
    public string? Location { get; private set; }
    public DateOnly? PlannedStartDate { get; private set; }
    public DateOnly? PlannedEndDate { get; private set; }
    public ProjectStatus Status { get; private set; }
    public string? Notes { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public string CreatedBy { get; private set; } = "system";
    public string UpdatedBy { get; private set; } = "system";

    public void Update(string name, string? description, string? location, DateOnly? startDate, DateOnly? endDate, ProjectStatus status, string? notes, string updatedBy)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("El nombre del proyecto es obligatorio.");
        if (startDate.HasValue && endDate.HasValue && endDate < startDate) throw new DomainException("La fecha final no puede ser anterior a la inicial.");
        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Location = string.IsNullOrWhiteSpace(location) ? null : location.Trim();
        PlannedStartDate = startDate;
        PlannedEndDate = endDate;
        Status = status;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        UpdatedBy = updatedBy;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}

public sealed class Estimate : Entity
{
    private readonly List<EstimateLaborLine> _laborLines = [];
    private readonly List<EstimateMaterialLine> _materialLines = [];
    private readonly List<EstimateToolLine> _toolLines = [];
    private readonly List<EstimateOtherExpenseLine> _otherExpenseLines = [];

    private Estimate() { }
    public Estimate(string estimateNumber, int revision, Guid customerId, Guid? projectId, string title, string? description, string currency, DateOnly? validUntil, string createdBy)
    {
        if (string.IsNullOrWhiteSpace(estimateNumber)) throw new DomainException("El número de presupuesto es obligatorio.");
        if (revision < 1) throw new DomainException("La revisión debe ser positiva.");
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException("El título es obligatorio.");
        EstimateNumber = estimateNumber.Trim();
        Revision = revision;
        CustomerId = customerId;
        ProjectId = projectId;
        Title = title.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Currency = string.IsNullOrWhiteSpace(currency) ? "PEN" : currency.Trim().ToUpperInvariant();
        ValidUntil = validUntil;
        CreatedBy = createdBy;
        UpdatedBy = createdBy;
        Recalculate();
    }

    public string EstimateNumber { get; private set; } = "";
    public int Revision { get; private set; } = 1;
    public Guid CustomerId { get; private set; }
    public Customer? Customer { get; private set; }
    public Guid? ProjectId { get; private set; }
    public Project? Project { get; private set; }
    public string Title { get; private set; } = "";
    public string? Description { get; private set; }
    public EstimateStatus Status { get; private set; } = EstimateStatus.Draft;
    public string Currency { get; private set; } = "PEN";
    public DateOnly? ValidUntil { get; private set; }
    public string? NotesForCustomer { get; private set; }
    public string? InternalNotes { get; private set; }
    public PricingMethod PricingMethod { get; private set; } = PricingMethod.Markup;
    public decimal ProfitPercentage { get; private set; }
    public decimal OverheadPercentage { get; private set; }
    public decimal FixedOverhead { get; private set; }
    public decimal TaxPercentage { get; private set; }
    public decimal LaborCost { get; private set; }
    public decimal TransportationCost { get; private set; }
    public decimal MaterialCost { get; private set; }
    public decimal ToolCost { get; private set; }
    public decimal OtherExpensesCost { get; private set; }
    public decimal DirectCost { get; private set; }
    public decimal OverheadAmount { get; private set; }
    public decimal CostBeforeProfit { get; private set; }
    public decimal ExpectedProfit { get; private set; }
    public decimal PreTaxSellingPrice { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal FinalPrice { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public string CreatedBy { get; private set; } = "system";
    public string UpdatedBy { get; private set; } = "system";
    public IReadOnlyCollection<EstimateLaborLine> LaborLines => _laborLines;
    public IReadOnlyCollection<EstimateMaterialLine> MaterialLines => _materialLines;
    public IReadOnlyCollection<EstimateToolLine> ToolLines => _toolLines;
    public IReadOnlyCollection<EstimateOtherExpenseLine> OtherExpenseLines => _otherExpenseLines;

    public void ConfigurePricing(PricingMethod method, decimal profitPercentage, decimal overheadPercentage, decimal fixedOverhead, decimal taxPercentage)
    {
        EnsureDraft();
        ValidatePercentage(profitPercentage, method == PricingMethod.TargetMargin);
        ValidatePercentage(overheadPercentage, false);
        ValidatePercentage(taxPercentage, false);
        Money.GuardNonNegative(fixedOverhead, nameof(fixedOverhead));
        PricingMethod = method;
        ProfitPercentage = profitPercentage;
        OverheadPercentage = overheadPercentage;
        FixedOverhead = fixedOverhead;
        TaxPercentage = taxPercentage;
        Recalculate();
    }

    public void UpdateNotes(string? customerNotes, string? internalNotes)
    {
        EnsureDraft();
        NotesForCustomer = string.IsNullOrWhiteSpace(customerNotes) ? null : customerNotes.Trim();
        InternalNotes = string.IsNullOrWhiteSpace(internalNotes) ? null : internalNotes.Trim();
    }

    public void AddLaborLine(Guid workerId, string workerName, string specialty, PaymentBasis rateBasis, decimal quantity, decimal costRate, TransportationMode transportationMode, decimal transportationUnitCost, decimal transportationQuantity, string? notes)
    {
        EnsureDraft();
        _laborLines.Add(new EstimateLaborLine(Id, workerId, workerName, specialty, rateBasis, quantity, costRate, transportationMode, transportationUnitCost, transportationQuantity, notes));
        Recalculate();
    }

    public void AddMaterialLine(Guid materialId, string name, string unit, decimal quantity, decimal unitCost, string? notes)
    {
        EnsureDraft();
        _materialLines.Add(new EstimateMaterialLine(Id, materialId, name, unit, quantity, unitCost, notes));
        Recalculate();
    }

    public void AddToolLine(Guid toolId, string name, ToolCostMethod method, decimal quantity, decimal usageQuantity, decimal rate, string? notes)
    {
        EnsureDraft();
        _toolLines.Add(new EstimateToolLine(Id, toolId, name, method, quantity, usageQuantity, rate, notes));
        Recalculate();
    }

    public void AddOtherExpense(string description, decimal quantity, decimal unitCost, string? notes)
    {
        EnsureDraft();
        _otherExpenseLines.Add(new EstimateOtherExpenseLine(Id, description, quantity, unitCost, notes));
        Recalculate();
    }

    public void Send()
    {
        if (Status != EstimateStatus.Draft) throw new DomainException("Solo un presupuesto borrador puede enviarse.");
        if (!_laborLines.Any() && !_materialLines.Any() && !_toolLines.Any() && !_otherExpenseLines.Any()) throw new DomainException("No se puede enviar un presupuesto sin partidas.");
        Status = EstimateStatus.Sent;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Accept()
    {
        if (Status != EstimateStatus.Sent) throw new DomainException("Solo un presupuesto enviado puede aceptarse.");
        Status = EstimateStatus.Accepted;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public Estimate CreateRevision(string estimateNumber, string user)
    {
        if (Status == EstimateStatus.Draft) throw new DomainException("Un borrador puede editarse sin crear revisión.");
        Status = EstimateStatus.Superseded;
        var next = new Estimate(estimateNumber, Revision + 1, CustomerId, ProjectId, Title, Description, Currency, ValidUntil, user);
        next.ConfigurePricing(PricingMethod, ProfitPercentage, OverheadPercentage, FixedOverhead, TaxPercentage);
        next.UpdateNotes(NotesForCustomer, InternalNotes);
        foreach (var line in _laborLines) next.AddLaborLine(line.WorkerId, line.WorkerNameSnapshot, line.SpecialtySnapshot, line.RateBasis, line.Quantity, line.CostRateSnapshot, line.TransportationMode, line.TransportationUnitCostSnapshot, line.TransportationQuantity, line.Notes);
        foreach (var line in _materialLines) next.AddMaterialLine(line.MaterialId, line.NameSnapshot, line.UnitSnapshot, line.Quantity, line.UnitCostSnapshot, line.Notes);
        foreach (var line in _toolLines) next.AddToolLine(line.ToolId, line.NameSnapshot, line.CostMethod, line.Quantity, line.UsageQuantity, line.UsageRateSnapshot, line.Notes);
        foreach (var line in _otherExpenseLines) next.AddOtherExpense(line.Description, line.Quantity, line.UnitCost, line.Notes);
        return next;
    }

    public void Recalculate()
    {
        LaborCost = Money.Currency(_laborLines.Sum(x => x.LaborCost));
        TransportationCost = Money.Currency(_laborLines.Sum(x => x.TransportationCost));
        MaterialCost = Money.Currency(_materialLines.Sum(x => x.TotalCost));
        ToolCost = Money.Currency(_toolLines.Sum(x => x.TotalCost));
        OtherExpensesCost = Money.Currency(_otherExpenseLines.Sum(x => x.TotalCost));
        DirectCost = Money.Currency(LaborCost + TransportationCost + MaterialCost + ToolCost + OtherExpensesCost);
        OverheadAmount = Money.Currency(FixedOverhead + DirectCost * OverheadPercentage);
        CostBeforeProfit = Money.Currency(DirectCost + OverheadAmount);
        PreTaxSellingPrice = PricingMethod == PricingMethod.Markup
            ? Money.Currency(CostBeforeProfit * (1 + ProfitPercentage))
            : Money.Currency(CostBeforeProfit / (1 - ProfitPercentage));
        ExpectedProfit = Money.Currency(PreTaxSellingPrice - CostBeforeProfit);
        TaxAmount = Money.Currency(PreTaxSellingPrice * TaxPercentage);
        FinalPrice = Money.Currency(PreTaxSellingPrice + TaxAmount);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private void EnsureDraft()
    {
        if (Status != EstimateStatus.Draft) throw new DomainException("Solo se puede modificar un presupuesto en borrador.");
    }

    private static void ValidatePercentage(decimal value, bool targetMargin)
    {
        if (value < 0) throw new DomainException("El porcentaje no puede ser negativo.");
        if (targetMargin && value >= 1) throw new DomainException("El margen objetivo debe ser menor a 100%.");
    }
}

public sealed class EstimateLaborLine
{
    private EstimateLaborLine() { }
    internal EstimateLaborLine(Guid estimateId, Guid workerId, string workerName, string specialty, PaymentBasis rateBasis, decimal quantity, decimal costRate, TransportationMode transportationMode, decimal transportationUnitCost, decimal transportationQuantity, string? notes)
    {
        Money.GuardNonNegative(quantity, nameof(quantity));
        Money.GuardNonNegative(costRate, nameof(costRate));
        Money.GuardNonNegative(transportationUnitCost, nameof(transportationUnitCost));
        Money.GuardNonNegative(transportationQuantity, nameof(transportationQuantity));
        Id = Guid.NewGuid();
        EstimateId = estimateId;
        WorkerId = workerId;
        WorkerNameSnapshot = workerName.Trim();
        SpecialtySnapshot = specialty.Trim();
        RateBasis = rateBasis;
        Quantity = quantity;
        CostRateSnapshot = costRate;
        LaborCost = Money.Currency(quantity * costRate);
        TransportationMode = transportationMode;
        TransportationUnitCostSnapshot = transportationUnitCost;
        TransportationQuantity = transportationQuantity;
        TransportationCost = Money.Currency(transportationUnitCost * transportationQuantity);
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }
    public Guid Id { get; private set; }
    public Guid EstimateId { get; private set; }
    public Guid WorkerId { get; private set; }
    public string WorkerNameSnapshot { get; private set; } = "";
    public string SpecialtySnapshot { get; private set; } = "";
    public PaymentBasis RateBasis { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal CostRateSnapshot { get; private set; }
    public decimal LaborCost { get; private set; }
    public TransportationMode TransportationMode { get; private set; }
    public decimal TransportationUnitCostSnapshot { get; private set; }
    public decimal TransportationQuantity { get; private set; }
    public decimal TransportationCost { get; private set; }
    public string? Notes { get; private set; }
}

public sealed class EstimateMaterialLine
{
    private EstimateMaterialLine() { }
    internal EstimateMaterialLine(Guid estimateId, Guid materialId, string name, string unit, decimal quantity, decimal unitCost, string? notes)
    {
        Money.GuardNonNegative(quantity, nameof(quantity));
        Money.GuardNonNegative(unitCost, nameof(unitCost));
        Id = Guid.NewGuid();
        EstimateId = estimateId;
        MaterialId = materialId;
        NameSnapshot = name.Trim();
        UnitSnapshot = unit.Trim();
        Quantity = quantity;
        UnitCostSnapshot = unitCost;
        TotalCost = Money.Currency(quantity * unitCost);
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }
    public Guid Id { get; private set; }
    public Guid EstimateId { get; private set; }
    public Guid MaterialId { get; private set; }
    public string NameSnapshot { get; private set; } = "";
    public string UnitSnapshot { get; private set; } = "";
    public decimal Quantity { get; private set; }
    public decimal UnitCostSnapshot { get; private set; }
    public decimal TotalCost { get; private set; }
    public string? Notes { get; private set; }
}

public sealed class EstimateToolLine
{
    private EstimateToolLine() { }
    internal EstimateToolLine(Guid estimateId, Guid toolId, string name, ToolCostMethod method, decimal quantity, decimal usageQuantity, decimal rate, string? notes)
    {
        Money.GuardNonNegative(quantity, nameof(quantity));
        Money.GuardNonNegative(usageQuantity, nameof(usageQuantity));
        Money.GuardNonNegative(rate, nameof(rate));
        Id = Guid.NewGuid();
        EstimateId = estimateId;
        ToolId = toolId;
        NameSnapshot = name.Trim();
        CostMethod = method;
        Quantity = quantity;
        UsageQuantity = usageQuantity;
        UsageRateSnapshot = rate;
        TotalCost = Money.Currency(quantity * usageQuantity * rate);
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }
    public Guid Id { get; private set; }
    public Guid EstimateId { get; private set; }
    public Guid ToolId { get; private set; }
    public string NameSnapshot { get; private set; } = "";
    public ToolCostMethod CostMethod { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UsageQuantity { get; private set; }
    public decimal UsageRateSnapshot { get; private set; }
    public decimal TotalCost { get; private set; }
    public string? Notes { get; private set; }
}

public sealed class EstimateOtherExpenseLine
{
    private EstimateOtherExpenseLine() { }
    internal EstimateOtherExpenseLine(Guid estimateId, string description, decimal quantity, decimal unitCost, string? notes)
    {
        if (string.IsNullOrWhiteSpace(description)) throw new DomainException("La descripción del gasto es obligatoria.");
        Money.GuardNonNegative(quantity, nameof(quantity));
        Money.GuardNonNegative(unitCost, nameof(unitCost));
        Id = Guid.NewGuid();
        EstimateId = estimateId;
        Description = description.Trim();
        Quantity = quantity;
        UnitCost = unitCost;
        TotalCost = Money.Currency(quantity * unitCost);
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }
    public Guid Id { get; private set; }
    public Guid EstimateId { get; private set; }
    public string Description { get; private set; } = "";
    public decimal Quantity { get; private set; }
    public decimal UnitCost { get; private set; }
    public decimal TotalCost { get; private set; }
    public string? Notes { get; private set; }
}

public sealed class ApplicationSetting : Entity
{
    private ApplicationSetting() { }
    public ApplicationSetting(string key, string value)
    {
        Key = key;
        Value = value;
    }
    public string Key { get; private set; } = "";
    public string Value { get; private set; } = "";
    public void Update(string value) => Value = value;
}
