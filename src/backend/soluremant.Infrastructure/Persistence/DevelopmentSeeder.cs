using Microsoft.EntityFrameworkCore;
using soluremant.Domain.Entities;
using DomainTool = soluremant.Domain.Entities.Tool;

namespace soluremant.Infrastructure.Persistence;

public sealed class DevelopmentSeeder(SoluremantDbContext db)
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (await db.Customers.AnyAsync(cancellationToken)) return;

        var person = new Customer(CustomerType.Person, "Rosa Martinez", "45678912", "rosa@example.test", "999 111 222", "Chorrillos, Lima", "Cliente particular de ejemplo");
        var company = new Customer(CustomerType.Company, "Constructora Ejemplo SAC", "20123456789", "contacto@constructora-ejemplo.test", "01 555 0101", "Av. Defensores del Morro, Chorrillos", "Empresa ficticia para desarrollo");
        var plumber = new Worker("Carlos Paredes", "Gasfitero", PaymentBasis.Hour, 25m, 160m, TransportationMode.Bus, 8m, "988 111 111", null);
        var electrician = new Worker("Luis Campos", "Electricista", PaymentBasis.Hour, 30m, 180m, TransportationMode.Bus, 8m, "988 222 222", null);
        var builder = new Worker("Miguel Torres", "Operario de construccion", PaymentBasis.Day, 20m, 150m, TransportationMode.Bus, 10m, "988 333 333", null);
        var cement = new Material("Cemento Sol", "bolsa", 32m, "Bolsa de cemento de uso general", "Proveedor local", null);
        var pipe = new Material("Tubo PVC 1/2", "unidad", 12.5m, "Tubo PVC sanitario", null, null);
        var cable = new Material("Cable electrico 12 AWG", "metro", 4.2m, "Cable para instalaciones internas", null, null);
        var mixer = new DomainTool("Mezcladora de cemento", OwnershipType.Owned, ToolCostMethod.Day, 20m, 80m, 120m, 1, "Equipo propio", 2400m, null);
        var drill = new DomainTool("Taladro percutor", OwnershipType.Owned, ToolCostMethod.Day, 8m, 35m, 50m, 2, "Herramienta electrica", 450m, null);
        var ladder = new DomainTool("Escalera", OwnershipType.Owned, ToolCostMethod.Fixed, 0m, 10m, 20m, 2, "Escalera multiproposito", 250m, null);

        db.AddRange(person, company, plumber, electrician, builder, cement, pipe, cable, mixer, drill, ladder);

        var project = new Project("PRO-2026-000001", "Mantenimiento de local en Chorrillos", company.Id, "Reparaciones generales y acabado", "Chorrillos, Lima", DateOnly.FromDateTime(DateTime.UtcNow), DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)), null, "seed");
        db.Projects.Add(project);

        var estimate = new Estimate("PRE-2026-000001", 1, company.Id, project.Id, "Presupuesto de mantenimiento general", "Trabajo de mantenimiento para local comercial", "PEN", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(15)), "seed");
        estimate.AddLaborLine(plumber.Id, plumber.Name, plumber.Specialty, PaymentBasis.Hour, 8m, plumber.DefaultHourlyCost, plumber.DefaultTransportationMode, plumber.DefaultTransportationFare, 1m, null);
        estimate.AddLaborLine(builder.Id, builder.Name, builder.Specialty, PaymentBasis.Day, 2m, builder.DefaultDailyCost, builder.DefaultTransportationMode, builder.DefaultTransportationFare, 2m, null);
        estimate.AddMaterialLine(cement.Id, cement.Name, cement.UnitOfMeasure, 20m, cement.DefaultUnitCost, null);
        estimate.AddToolLine(mixer.Id, mixer.Name, ToolCostMethod.Day, 1m, 2m, mixer.DefaultDailyCost, null);
        estimate.AddOtherExpense("Eliminacion de desmonte", 1m, 100m, null);
        estimate.ConfigurePricing(PricingMethod.Markup, 0.20m, 0.05m, 50m, 0.18m);
        db.Estimates.Add(estimate);

        db.ApplicationSettings.AddRange(
            new ApplicationSetting("CompanyName", "Soluremant"),
            new ApplicationSetting("DefaultCurrency", "PEN"),
            new ApplicationSetting("DefaultLocale", "es-PE"),
            new ApplicationSetting("DefaultMarkupPercentage", "0.20"),
            new ApplicationSetting("DefaultMarginPercentage", "0.20"),
            new ApplicationSetting("DefaultOverheadPercentage", "0.05"),
            new ApplicationSetting("DefaultTaxPercentage", "0"));

        await db.SaveChangesAsync(cancellationToken);
    }
}
