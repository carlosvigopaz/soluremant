using soluremant.Domain.Entities;

namespace soluremant.Api.Endpoints;

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);

public sealed record CustomerRequest(CustomerType Type, string DisplayName, string? DocumentNumber, string? Email, string? Telephone, string? Address, string? Notes);
public sealed record WorkerRequest(string Name, string Specialty, PaymentBasis DefaultPaymentBasis, decimal DefaultHourlyCost, decimal DefaultDailyCost, TransportationMode DefaultTransportationMode, decimal DefaultTransportationFare, string? Telephone, string? Notes);
public sealed record MaterialRequest(string Name, string UnitOfMeasure, decimal DefaultUnitCost, string? Description, string? PreferredSupplier, string? Notes);
public sealed record ToolRequest(string Name, OwnershipType OwnershipType, ToolCostMethod DefaultCostMethod, decimal DefaultHourlyCost, decimal DefaultDailyCost, decimal DefaultFixedCost, int QuantityAvailable, string? Description, decimal? PurchaseCost, string? Notes);
public sealed record ProjectRequest(string Name, Guid CustomerId, string? Description, string? Location, DateOnly? PlannedStartDate, DateOnly? PlannedEndDate, ProjectStatus Status, string? Notes);

public sealed record EstimateRequest(
    Guid CustomerId,
    Guid? ProjectId,
    string Title,
    string? Description,
    DateOnly? ValidUntil,
    PricingMethod PricingMethod,
    decimal ProfitPercentage,
    decimal OverheadPercentage,
    decimal FixedOverhead,
    decimal TaxPercentage,
    string? NotesForCustomer,
    string? InternalNotes,
    IReadOnlyList<LaborLineRequest> LaborLines,
    IReadOnlyList<MaterialLineRequest> MaterialLines,
    IReadOnlyList<ToolLineRequest> ToolLines,
    IReadOnlyList<OtherExpenseLineRequest> OtherExpenseLines);

public sealed record LaborLineRequest(Guid WorkerId, PaymentBasis RateBasis, decimal Quantity, decimal? CostRate, TransportationMode? TransportationMode, decimal? TransportationUnitCost, decimal TransportationQuantity, string? Notes);
public sealed record MaterialLineRequest(Guid MaterialId, decimal Quantity, decimal? UnitCost, string? Notes);
public sealed record ToolLineRequest(Guid ToolId, ToolCostMethod? CostMethod, decimal Quantity, decimal UsageQuantity, decimal? UsageRate, string? Notes);
public sealed record OtherExpenseLineRequest(string Description, decimal Quantity, decimal UnitCost, string? Notes);

public sealed record EstimateListItem(Guid Id, string EstimateNumber, int Revision, string Title, string Customer, EstimateStatus Status, decimal DirectCost, decimal FinalPrice, DateTimeOffset UpdatedAt);

public sealed record EstimateDetailResponse(
    Guid Id,
    string EstimateNumber,
    int Revision,
    string Title,
    string Customer,
    EstimateStatus Status,
    string? Description,
    DateOnly? ValidUntil,
    decimal LaborCost,
    decimal TransportationCost,
    decimal MaterialCost,
    decimal ToolCost,
    decimal OtherExpensesCost,
    decimal DirectCost,
    decimal OverheadAmount,
    decimal CostBeforeProfit,
    decimal ExpectedProfit,
    decimal PreTaxSellingPrice,
    decimal TaxAmount,
    decimal FinalPrice,
    IReadOnlyCollection<object> LaborLines,
    IReadOnlyCollection<object> MaterialLines,
    IReadOnlyCollection<object> ToolLines,
    IReadOnlyCollection<object> OtherExpenseLines);
