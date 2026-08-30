using soluremant.Domain.Common;
using soluremant.Domain.Entities;
using DomainTool = soluremant.Domain.Entities.Tool;

namespace soluremant.Domain.Tests;

public sealed class EstimateCalculationTests
{
    [Fact]
    public void AcceptanceScenario_UsesMarkupAndRoundsCurrency()
    {
        var estimate = AcceptanceEstimate(PricingMethod.Markup);

        Assert.Equal(500m, estimate.LaborCost);
        Assert.Equal(28m, estimate.TransportationCost);
        Assert.Equal(640m, estimate.MaterialCost);
        Assert.Equal(160m, estimate.ToolCost);
        Assert.Equal(100m, estimate.OtherExpensesCost);
        Assert.Equal(1428m, estimate.DirectCost);
        Assert.Equal(121.40m, estimate.OverheadAmount);
        Assert.Equal(1549.40m, estimate.CostBeforeProfit);
        Assert.Equal(1859.28m, estimate.PreTaxSellingPrice);
        Assert.Equal(309.88m, estimate.ExpectedProfit);
        Assert.Equal(334.67m, estimate.TaxAmount);
        Assert.Equal(2193.95m, estimate.FinalPrice);
    }

    [Fact]
    public void TargetMargin_IsDifferentFromMarkup()
    {
        var estimate = AcceptanceEstimate(PricingMethod.TargetMargin);

        Assert.Equal(1936.75m, estimate.PreTaxSellingPrice);
        Assert.Equal(387.35m, estimate.ExpectedProfit);
    }

    [Theory]
    [InlineData(-1, 0, 0)]
    [InlineData(1, -1, 0)]
    [InlineData(1, 1, -1)]
    public void LaborLine_RejectsNegativeValues(decimal quantity, decimal rate, decimal transport)
    {
        var estimate = NewEstimate();
        Assert.Throws<DomainException>(() => estimate.AddLaborLine(Guid.NewGuid(), "Carlos", "Gasfitero", PaymentBasis.Hour, quantity, rate, TransportationMode.Bus, transport, 1m, null));
    }

    [Fact]
    public void TargetMargin_MustBeLessThanOneHundredPercent()
    {
        var estimate = NewEstimate();
        Assert.Throws<DomainException>(() => estimate.ConfigurePricing(PricingMethod.TargetMargin, 1m, 0m, 0m, 0m));
    }

    [Fact]
    public void SentEstimate_CannotBeMutated()
    {
        var estimate = AcceptanceEstimate(PricingMethod.Markup);
        estimate.Send();

        Assert.Throws<DomainException>(() => estimate.AddOtherExpense("Extra", 1m, 10m, null));
    }

    [Fact]
    public void AcceptedEstimate_MustHaveBeenSent()
    {
        var estimate = AcceptanceEstimate(PricingMethod.Markup);

        Assert.Throws<DomainException>(estimate.Accept);
        estimate.Send();
        estimate.Accept();
        Assert.Equal(EstimateStatus.Accepted, estimate.Status);
    }

    [Fact]
    public void Revision_SnapshotsExistingCommercialInformation()
    {
        var estimate = AcceptanceEstimate(PricingMethod.Markup);
        estimate.Send();

        var revision = estimate.CreateRevision("PRE-2026-000002", "tester");

        Assert.Equal(EstimateStatus.Superseded, estimate.Status);
        Assert.Equal(2, revision.Revision);
        Assert.Equal(estimate.FinalPrice, revision.FinalPrice);
    }

    [Fact]
    public void CatalogPriceChanges_DoNotChangeEstimateSnapshot()
    {
        var material = new Material("Cemento", "bolsa", 32m, null, null, null);
        var estimate = NewEstimate();
        estimate.AddMaterialLine(material.Id, material.Name, material.UnitOfMeasure, 20m, material.DefaultUnitCost, null);

        material.Update("Cemento", "bolsa", 45m, null, null, null);
        estimate.Recalculate();

        Assert.Equal(640m, estimate.MaterialCost);
        Assert.Equal(32m, estimate.MaterialLines.Single().UnitCostSnapshot);
    }

    [Fact]
    public void WorkerToolAndTransportValues_AreSnapshotted()
    {
        var worker = new Worker("Carlos", "Gasfitero", PaymentBasis.Hour, 25m, 150m, TransportationMode.Bus, 8m, null, null);
        var tool = new DomainTool("Mezcladora", OwnershipType.Owned, ToolCostMethod.Day, 10m, 80m, 100m, 1, null, null, null);
        var estimate = NewEstimate();
        estimate.AddLaborLine(worker.Id, worker.Name, worker.Specialty, PaymentBasis.Hour, 8m, worker.DefaultHourlyCost, worker.DefaultTransportationMode, worker.DefaultTransportationFare, 1m, null);
        estimate.AddToolLine(tool.Id, tool.Name, ToolCostMethod.Day, 1m, 2m, tool.DefaultDailyCost, null);

        worker.Update("Carlos", "Gasfitero", PaymentBasis.Hour, 40m, 250m, TransportationMode.Taxi, 20m, null, null);
        tool.Update("Mezcladora", OwnershipType.Owned, ToolCostMethod.Day, 20m, 120m, 200m, 1, null, null, null);
        estimate.Recalculate();

        Assert.Equal(200m, estimate.LaborCost);
        Assert.Equal(8m, estimate.TransportationCost);
        Assert.Equal(160m, estimate.ToolCost);
    }

    [Fact]
    public void FixedOverhead_AndPercentageOverhead_AreCombined()
    {
        var estimate = NewEstimate();
        estimate.AddOtherExpense("Permiso", 1m, 100m, null);
        estimate.ConfigurePricing(PricingMethod.Markup, 0m, 0.10m, 50m, 0m);

        Assert.Equal(60m, estimate.OverheadAmount);
        Assert.Equal(160m, estimate.FinalPrice);
    }

    private static Estimate AcceptanceEstimate(PricingMethod method)
    {
        var estimate = NewEstimate();
        estimate.AddLaborLine(Guid.NewGuid(), "Gasfitero", "Gasfiteria", PaymentBasis.Hour, 8m, 25m, TransportationMode.Bus, 8m, 1m, null);
        estimate.AddLaborLine(Guid.NewGuid(), "Operario", "Construccion", PaymentBasis.Day, 2m, 150m, TransportationMode.Bus, 10m, 2m, null);
        estimate.AddMaterialLine(Guid.NewGuid(), "Cemento", "bolsa", 20m, 32m, null);
        estimate.AddToolLine(Guid.NewGuid(), "Mezcladora", ToolCostMethod.Day, 1m, 2m, 80m, null);
        estimate.AddOtherExpense("Eliminacion de desmonte", 1m, 100m, null);
        estimate.ConfigurePricing(method, 0.20m, 0.05m, 50m, 0.18m);
        return estimate;
    }

    private static Estimate NewEstimate() =>
        new("PRE-2026-000001", 1, Guid.NewGuid(), null, "Mantenimiento", null, "PEN", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(15)), "tester");
}
