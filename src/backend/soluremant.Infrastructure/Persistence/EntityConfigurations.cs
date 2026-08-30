using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using soluremant.Domain.Entities;

namespace soluremant.Infrastructure.Persistence;

internal static class ModelBuilderExtensions
{
    public static PropertyBuilder<decimal> HasMoneyPrecision(this PropertyBuilder<decimal> builder) => builder.HasPrecision(18, 4);
    public static PropertyBuilder<decimal?> HasNullableMoneyPrecision(this PropertyBuilder<decimal?> builder) => builder.HasPrecision(18, 4);
}

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> b)
    {
        b.ToTable("customers");
        b.HasKey(x => x.Id);
        b.Property(x => x.DisplayName).HasMaxLength(240).IsRequired();
        b.Property(x => x.DocumentNumber).HasMaxLength(32);
        b.Property(x => x.Email).HasMaxLength(240);
        b.Property(x => x.Telephone).HasMaxLength(80);
        b.Property(x => x.Address).HasMaxLength(500);
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.HasIndex(x => x.DisplayName);
        b.HasIndex(x => x.DocumentNumber).IsUnique().HasFilter("\"DocumentNumber\" IS NOT NULL");
    }
}

public sealed class WorkerConfiguration : IEntityTypeConfiguration<Worker>
{
    public void Configure(EntityTypeBuilder<Worker> b)
    {
        b.ToTable("workers");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(180).IsRequired();
        b.Property(x => x.Specialty).HasMaxLength(120).IsRequired();
        b.Property(x => x.DefaultHourlyCost).HasMoneyPrecision();
        b.Property(x => x.DefaultDailyCost).HasMoneyPrecision();
        b.Property(x => x.DefaultTransportationFare).HasMoneyPrecision();
        b.Property(x => x.Telephone).HasMaxLength(80);
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.HasIndex(x => x.Name);
    }
}

public sealed class MaterialConfiguration : IEntityTypeConfiguration<Material>
{
    public void Configure(EntityTypeBuilder<Material> b)
    {
        b.ToTable("materials");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(180).IsRequired();
        b.Property(x => x.UnitOfMeasure).HasMaxLength(40).IsRequired();
        b.Property(x => x.DefaultUnitCost).HasMoneyPrecision();
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.PreferredSupplier).HasMaxLength(240);
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.HasIndex(x => x.Name);
    }
}

public sealed class ToolConfiguration : IEntityTypeConfiguration<Tool>
{
    public void Configure(EntityTypeBuilder<Tool> b)
    {
        b.ToTable("tools");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(180).IsRequired();
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.PurchaseCost).HasNullableMoneyPrecision();
        b.Property(x => x.DefaultHourlyCost).HasMoneyPrecision();
        b.Property(x => x.DefaultDailyCost).HasMoneyPrecision();
        b.Property(x => x.DefaultFixedCost).HasMoneyPrecision();
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.HasIndex(x => x.Name);
    }
}

public sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> b)
    {
        b.ToTable("projects");
        b.HasKey(x => x.Id);
        b.Property(x => x.ProjectNumber).HasMaxLength(40).IsRequired();
        b.Property(x => x.Name).HasMaxLength(240).IsRequired();
        b.Property(x => x.Description).HasMaxLength(2000);
        b.Property(x => x.Location).HasMaxLength(500);
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.Property(x => x.CreatedBy).HasMaxLength(180);
        b.Property(x => x.UpdatedBy).HasMaxLength(180);
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.ProjectNumber).IsUnique();
        b.HasIndex(x => x.Status);
    }
}

public sealed class EstimateConfiguration : IEntityTypeConfiguration<Estimate>
{
    public void Configure(EntityTypeBuilder<Estimate> b)
    {
        b.ToTable("estimates");
        b.HasKey(x => x.Id);
        b.Property(x => x.EstimateNumber).HasMaxLength(40).IsRequired();
        b.Property(x => x.Title).HasMaxLength(240).IsRequired();
        b.Property(x => x.Description).HasMaxLength(2000);
        b.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        b.Property(x => x.NotesForCustomer).HasMaxLength(2000);
        b.Property(x => x.InternalNotes).HasMaxLength(2000);
        b.Property(x => x.CreatedBy).HasMaxLength(180);
        b.Property(x => x.UpdatedBy).HasMaxLength(180);
        foreach (var prop in new[] { nameof(Estimate.ProfitPercentage), nameof(Estimate.OverheadPercentage), nameof(Estimate.FixedOverhead), nameof(Estimate.TaxPercentage), nameof(Estimate.LaborCost), nameof(Estimate.TransportationCost), nameof(Estimate.MaterialCost), nameof(Estimate.ToolCost), nameof(Estimate.OtherExpensesCost), nameof(Estimate.DirectCost), nameof(Estimate.OverheadAmount), nameof(Estimate.CostBeforeProfit), nameof(Estimate.ExpectedProfit), nameof(Estimate.PreTaxSellingPrice), nameof(Estimate.TaxAmount), nameof(Estimate.FinalPrice) })
            b.Property<decimal>(prop).HasPrecision(18, 4);
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.SetNull);
        b.HasIndex(x => new { x.EstimateNumber, x.Revision }).IsUnique();
        b.HasIndex(x => x.Status);
        b.Navigation(x => x.LaborLines).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Navigation(x => x.MaterialLines).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Navigation(x => x.ToolLines).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Navigation(x => x.OtherExpenseLines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class EstimateLaborLineConfiguration : IEntityTypeConfiguration<EstimateLaborLine>
{
    public void Configure(EntityTypeBuilder<EstimateLaborLine> b)
    {
        b.ToTable("estimate_labor_lines");
        b.HasKey(x => x.Id);
        b.Property(x => x.WorkerNameSnapshot).HasMaxLength(180).IsRequired();
        b.Property(x => x.SpecialtySnapshot).HasMaxLength(120).IsRequired();
        b.Property(x => x.Quantity).HasMoneyPrecision();
        b.Property(x => x.CostRateSnapshot).HasMoneyPrecision();
        b.Property(x => x.LaborCost).HasMoneyPrecision();
        b.Property(x => x.TransportationUnitCostSnapshot).HasMoneyPrecision();
        b.Property(x => x.TransportationQuantity).HasMoneyPrecision();
        b.Property(x => x.TransportationCost).HasMoneyPrecision();
        b.Property(x => x.Notes).HasMaxLength(1000);
    }
}

public sealed class EstimateMaterialLineConfiguration : IEntityTypeConfiguration<EstimateMaterialLine>
{
    public void Configure(EntityTypeBuilder<EstimateMaterialLine> b)
    {
        b.ToTable("estimate_material_lines");
        b.HasKey(x => x.Id);
        b.Property(x => x.NameSnapshot).HasMaxLength(180).IsRequired();
        b.Property(x => x.UnitSnapshot).HasMaxLength(40).IsRequired();
        b.Property(x => x.Quantity).HasMoneyPrecision();
        b.Property(x => x.UnitCostSnapshot).HasMoneyPrecision();
        b.Property(x => x.TotalCost).HasMoneyPrecision();
        b.Property(x => x.Notes).HasMaxLength(1000);
    }
}

public sealed class EstimateToolLineConfiguration : IEntityTypeConfiguration<EstimateToolLine>
{
    public void Configure(EntityTypeBuilder<EstimateToolLine> b)
    {
        b.ToTable("estimate_tool_lines");
        b.HasKey(x => x.Id);
        b.Property(x => x.NameSnapshot).HasMaxLength(180).IsRequired();
        b.Property(x => x.Quantity).HasMoneyPrecision();
        b.Property(x => x.UsageQuantity).HasMoneyPrecision();
        b.Property(x => x.UsageRateSnapshot).HasMoneyPrecision();
        b.Property(x => x.TotalCost).HasMoneyPrecision();
        b.Property(x => x.Notes).HasMaxLength(1000);
    }
}

public sealed class EstimateOtherExpenseLineConfiguration : IEntityTypeConfiguration<EstimateOtherExpenseLine>
{
    public void Configure(EntityTypeBuilder<EstimateOtherExpenseLine> b)
    {
        b.ToTable("estimate_other_expense_lines");
        b.HasKey(x => x.Id);
        b.Property(x => x.Description).HasMaxLength(240).IsRequired();
        b.Property(x => x.Quantity).HasMoneyPrecision();
        b.Property(x => x.UnitCost).HasMoneyPrecision();
        b.Property(x => x.TotalCost).HasMoneyPrecision();
        b.Property(x => x.Notes).HasMaxLength(1000);
    }
}

public sealed class ApplicationSettingConfiguration : IEntityTypeConfiguration<ApplicationSetting>
{
    public void Configure(EntityTypeBuilder<ApplicationSetting> b)
    {
        b.ToTable("application_settings");
        b.HasKey(x => x.Id);
        b.Property(x => x.Key).HasMaxLength(120).IsRequired();
        b.Property(x => x.Value).HasMaxLength(1000).IsRequired();
        b.HasIndex(x => x.Key).IsUnique();
    }
}
