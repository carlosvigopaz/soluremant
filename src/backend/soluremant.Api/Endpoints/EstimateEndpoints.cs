using Microsoft.EntityFrameworkCore;
using soluremant.Api.Security;
using soluremant.Application.Features.Estimates;
using soluremant.Domain.Entities;
using soluremant.Infrastructure.Persistence;

namespace soluremant.Api.Endpoints;

public static class EstimateEndpoints
{
    public static IEndpointRouteBuilder MapEstimateEndpoints(this IEndpointRouteBuilder app)
    {
        var estimates = app.MapGroup("/api/v1/estimates").RequireAuthorization(AuthConstants.CanView);
        estimates.MapGet("/", Search);
        estimates.MapGet("/{id:guid}", Get);
        estimates.MapGet("/{id:guid}/print", PrintPreview);
        estimates.MapPost("/", Create).RequireAuthorization(AuthConstants.CanManage);
        estimates.MapPost("/{id:guid}/send", Send).RequireAuthorization(AuthConstants.CanManage);
        estimates.MapPost("/{id:guid}/accept", Accept).RequireAuthorization(AuthConstants.CanManage);
        estimates.MapPost("/{id:guid}/revisions", CreateRevision).RequireAuthorization(AuthConstants.CanManage);
        return app;
    }

    private static async Task<PagedResponse<EstimateListItem>> Search(string? search, EstimateStatus? status, int? page, int? pageSize, SoluremantDbContext db, CancellationToken ct)
    {
        var pageValue = Math.Max(page ?? 1, 1);
        var pageSizeValue = Math.Clamp((pageSize is null or <= 0) ? 20 : pageSize.Value, 1, 100);
        IQueryable<Estimate> query = db.Estimates.AsNoTracking().Include(x => x.Customer);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Title.Contains(search) || x.EstimateNumber.Contains(search) || x.Customer!.DisplayName.Contains(search));
        if (status.HasValue) query = query.Where(x => x.Status == status);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.UpdatedAt)
            .Skip((pageValue - 1) * pageSizeValue).Take(pageSizeValue)
            .Select(x => new EstimateListItem(x.Id, x.EstimateNumber, x.Revision, x.Title, x.Customer!.DisplayName, x.Status, x.DirectCost, x.FinalPrice, x.UpdatedAt))
            .ToListAsync(ct);
        return new(items, pageValue, pageSizeValue, total);
    }

    private static async Task<IResult> Get(Guid id, SoluremantDbContext db, CancellationToken ct)
    {
        var estimate = await db.Estimates.AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Project)
            .Include(x => x.LaborLines)
            .Include(x => x.MaterialLines)
            .Include(x => x.ToolLines)
            .Include(x => x.OtherExpenseLines)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        return estimate is null ? EndpointHelpers.NotFoundProblem("El presupuesto no existe.") : Results.Ok(ToDetailResponse(estimate));
    }

    private static async Task<IResult> PrintPreview(Guid id, SoluremantDbContext db, CancellationToken ct)
    {
        var estimate = await db.Estimates.AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.MaterialLines)
            .Include(x => x.ToolLines)
            .Include(x => x.OtherExpenseLines)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (estimate is null) return EndpointHelpers.NotFoundProblem("El presupuesto no existe.");

        var customerLines = estimate.MaterialLines.Select(x => new { description = x.NameSnapshot, quantity = x.Quantity, unit = x.UnitSnapshot, amount = x.TotalCost })
            .Concat(estimate.ToolLines.Select(x => new { description = x.NameSnapshot, quantity = x.Quantity * x.UsageQuantity, unit = x.CostMethod.ToString(), amount = x.TotalCost }))
            .Concat(estimate.OtherExpenseLines.Select(x => new { description = x.Description, quantity = x.Quantity, unit = "servicio", amount = x.TotalCost }))
            .ToList();
        if (estimate.LaborCost + estimate.TransportationCost > 0)
            customerLines.Insert(0, new { description = "Mano de obra y transporte", quantity = 1m, unit = "servicio", amount = estimate.LaborCost + estimate.TransportationCost });

        return Results.Ok(new
        {
            company = "Soluremant",
            estimate.EstimateNumber,
            estimate.Revision,
            customer = estimate.Customer!.DisplayName,
            estimate.Title,
            estimate.Description,
            date = estimate.CreatedAt,
            estimate.ValidUntil,
            lines = customerLines,
            estimate.NotesForCustomer,
            totals = new { estimate.PreTaxSellingPrice, estimate.TaxAmount, estimate.FinalPrice, estimate.Currency }
        });
    }

    private static async Task<IResult> Create(EstimateRequest request, HttpContext http, SoluremantDbContext db, CancellationToken ct)
    {
        if (!await db.Customers.AnyAsync(x => x.Id == request.CustomerId, ct)) return EndpointHelpers.ValidationProblem("El cliente seleccionado no existe.");
        if (request.ProjectId.HasValue && !await db.Projects.AnyAsync(x => x.Id == request.ProjectId, ct)) return EndpointHelpers.ValidationProblem("El proyecto seleccionado no existe.");

        for (var attempt = 0; attempt < 3; attempt++)
        {
            var number = await NextEstimateNumber(db, ct);
            var estimate = new Estimate(number, 1, request.CustomerId, request.ProjectId, request.Title, request.Description, "PEN", request.ValidUntil, http.CurrentUser());
            estimate.ConfigurePricing(request.PricingMethod, request.ProfitPercentage, request.OverheadPercentage, request.FixedOverhead, request.TaxPercentage);
            estimate.UpdateNotes(request.NotesForCustomer, request.InternalNotes);

            foreach (var line in request.LaborLines)
            {
                var worker = await db.Workers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == line.WorkerId && x.Active, ct);
                if (worker is null) return EndpointHelpers.ValidationProblem("Uno de los trabajadores no existe o esta inactivo.");
                var rate = line.CostRate ?? (line.RateBasis == PaymentBasis.Hour ? worker.DefaultHourlyCost : worker.DefaultDailyCost);
                estimate.AddLaborLine(worker.Id, worker.Name, worker.Specialty, line.RateBasis, line.Quantity, rate, line.TransportationMode ?? worker.DefaultTransportationMode, line.TransportationUnitCost ?? worker.DefaultTransportationFare, line.TransportationQuantity, line.Notes);
            }

            foreach (var line in request.MaterialLines)
            {
                var material = await db.Materials.AsNoTracking().FirstOrDefaultAsync(x => x.Id == line.MaterialId && x.Active, ct);
                if (material is null) return EndpointHelpers.ValidationProblem("Uno de los materiales no existe o esta inactivo.");
                estimate.AddMaterialLine(material.Id, material.Name, material.UnitOfMeasure, line.Quantity, line.UnitCost ?? material.DefaultUnitCost, line.Notes);
            }

            foreach (var line in request.ToolLines)
            {
                var tool = await db.Tools.AsNoTracking().FirstOrDefaultAsync(x => x.Id == line.ToolId && x.Active, ct);
                if (tool is null) return EndpointHelpers.ValidationProblem("Una de las herramientas no existe o esta inactiva.");
                var method = line.CostMethod ?? tool.DefaultCostMethod;
                var rate = line.UsageRate ?? method switch
                {
                    ToolCostMethod.Hour => tool.DefaultHourlyCost,
                    ToolCostMethod.Day => tool.DefaultDailyCost,
                    _ => tool.DefaultFixedCost
                };
                estimate.AddToolLine(tool.Id, tool.Name, method, line.Quantity, line.UsageQuantity, rate, line.Notes);
            }

            foreach (var line in request.OtherExpenseLines)
                estimate.AddOtherExpense(line.Description, line.Quantity, line.UnitCost, line.Notes);

            db.Estimates.Add(estimate);
            try
            {
                await db.SaveChangesAsync(ct);
                return Results.Created($"/api/v1/estimates/{estimate.Id}", estimate);
            }
            catch (DbUpdateException) when (attempt < 2)
            {
                db.ChangeTracker.Clear();
            }
        }

        return EndpointHelpers.ValidationProblem("No se pudo generar un numero de presupuesto unico.");
    }

    private static async Task<IResult> Send(Guid id, SoluremantDbContext db, CancellationToken ct)
    {
        var estimate = await db.Estimates.Include(x => x.LaborLines).Include(x => x.MaterialLines).Include(x => x.ToolLines).Include(x => x.OtherExpenseLines).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (estimate is null) return EndpointHelpers.NotFoundProblem("El presupuesto no existe.");
        estimate.Send();
        await db.SaveChangesAsync(ct);
        return Results.Ok(estimate);
    }

    private static async Task<IResult> Accept(Guid id, SoluremantDbContext db, CancellationToken ct)
    {
        var estimate = await db.Estimates.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (estimate is null) return EndpointHelpers.NotFoundProblem("El presupuesto no existe.");
        estimate.Accept();
        await db.SaveChangesAsync(ct);
        return Results.Ok(estimate);
    }

    private static async Task<IResult> CreateRevision(Guid id, HttpContext http, SoluremantDbContext db, CancellationToken ct)
    {
        var estimate = await db.Estimates.Include(x => x.LaborLines).Include(x => x.MaterialLines).Include(x => x.ToolLines).Include(x => x.OtherExpenseLines).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (estimate is null) return EndpointHelpers.NotFoundProblem("El presupuesto no existe.");
        var revision = estimate.CreateRevision(await NextEstimateNumber(db, ct), http.CurrentUser());
        db.Estimates.Add(revision);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/estimates/{revision.Id}", revision);
    }

    private static async Task<string> NextEstimateNumber(SoluremantDbContext db, CancellationToken ct)
    {
        var year = DateTime.UtcNow.Year;
        var prefix = $"PRE-{year}-";
        var count = await db.Estimates.CountAsync(x => x.EstimateNumber.StartsWith(prefix), ct) + 1;
        return $"{prefix}{count:000000}";
    }

    private static EstimateDetailResponse ToDetailResponse(Estimate estimate) => new(
        estimate.Id,
        estimate.EstimateNumber,
        estimate.Revision,
        estimate.Title,
        estimate.Customer?.DisplayName ?? "",
        estimate.Status,
        estimate.Description,
        estimate.ValidUntil,
        estimate.LaborCost,
        estimate.TransportationCost,
        estimate.MaterialCost,
        estimate.ToolCost,
        estimate.OtherExpensesCost,
        estimate.DirectCost,
        estimate.OverheadAmount,
        estimate.CostBeforeProfit,
        estimate.ExpectedProfit,
        estimate.PreTaxSellingPrice,
        estimate.TaxAmount,
        estimate.FinalPrice,
        estimate.LaborLines.Select(x => new
        {
            x.Id,
            x.WorkerNameSnapshot,
            x.SpecialtySnapshot,
            x.Quantity,
            x.CostRateSnapshot,
            x.LaborCost,
            x.TransportationCost
        }).Cast<object>().ToList(),
        estimate.MaterialLines.Select(x => new
        {
            x.Id,
            x.NameSnapshot,
            x.UnitSnapshot,
            x.Quantity,
            x.UnitCostSnapshot,
            x.TotalCost
        }).Cast<object>().ToList(),
        estimate.ToolLines.Select(x => new
        {
            x.Id,
            x.NameSnapshot,
            x.Quantity,
            x.UsageQuantity,
            x.UsageRateSnapshot,
            x.TotalCost
        }).Cast<object>().ToList(),
        estimate.OtherExpenseLines.Select(x => new
        {
            x.Id,
            x.Description,
            x.Quantity,
            x.UnitCost,
            x.TotalCost
        }).Cast<object>().ToList());
}
