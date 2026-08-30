using soluremant.Domain.Entities;

namespace soluremant.Application.Features.Estimates;

public sealed record EstimateTotalsDto(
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
    decimal FinalPrice);

public static class EstimateMappings
{
    public static EstimateTotalsDto ToTotals(this Estimate estimate) =>
        new(estimate.LaborCost, estimate.TransportationCost, estimate.MaterialCost, estimate.ToolCost,
            estimate.OtherExpensesCost, estimate.DirectCost, estimate.OverheadAmount, estimate.CostBeforeProfit,
            estimate.ExpectedProfit, estimate.PreTaxSellingPrice, estimate.TaxAmount, estimate.FinalPrice);
}
