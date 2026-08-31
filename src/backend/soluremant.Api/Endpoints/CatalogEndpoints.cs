using Microsoft.EntityFrameworkCore;
using soluremant.Api.Security;
using soluremant.Domain.Entities;
using soluremant.Infrastructure.Persistence;
using DomainTool = soluremant.Domain.Entities.Tool;

namespace soluremant.Api.Endpoints;

public static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/v1").RequireAuthorization(AuthConstants.CanView);
        api.MapGet("/dashboard", Dashboard);

        var customers = api.MapGroup("/customers");
        customers.MapGet("/", ListCustomers);
        customers.MapGet("/{id:guid}", GetCustomer);
        customers.MapPost("/", CreateCustomer).RequireAuthorization(AuthConstants.CanManage);
        customers.MapPut("/{id:guid}", UpdateCustomer).RequireAuthorization(AuthConstants.CanManage);
        customers.MapDelete("/{id:guid}", DeleteCustomer).RequireAuthorization(AuthConstants.CanManage);

        var workers = api.MapGroup("/workers");
        workers.MapGet("/", ListWorkers);
        workers.MapGet("/{id:guid}", GetWorker);
        workers.MapPost("/", CreateWorker).RequireAuthorization(AuthConstants.CanManage);
        workers.MapPut("/{id:guid}", UpdateWorker).RequireAuthorization(AuthConstants.CanManage);
        workers.MapDelete("/{id:guid}", DeleteWorker).RequireAuthorization(AuthConstants.CanManage);

        var materials = api.MapGroup("/materials");
        materials.MapGet("/", ListMaterials);
        materials.MapGet("/{id:guid}", GetMaterial);
        materials.MapPost("/", CreateMaterial).RequireAuthorization(AuthConstants.CanManage);
        materials.MapPut("/{id:guid}", UpdateMaterial).RequireAuthorization(AuthConstants.CanManage);
        materials.MapDelete("/{id:guid}", DeleteMaterial).RequireAuthorization(AuthConstants.CanManage);

        var tools = api.MapGroup("/tools");
        tools.MapGet("/", ListTools);
        tools.MapGet("/{id:guid}", GetTool);
        tools.MapPost("/", CreateTool).RequireAuthorization(AuthConstants.CanManage);
        tools.MapPut("/{id:guid}", UpdateTool).RequireAuthorization(AuthConstants.CanManage);
        tools.MapDelete("/{id:guid}", DeleteTool).RequireAuthorization(AuthConstants.CanManage);

        var projects = api.MapGroup("/projects");
        projects.MapGet("/", ListProjects);
        projects.MapGet("/{id:guid}", GetProject);
        projects.MapPost("/", CreateProject).RequireAuthorization(AuthConstants.CanManage);
        projects.MapPut("/{id:guid}", UpdateProject).RequireAuthorization(AuthConstants.CanManage);
        projects.MapDelete("/{id:guid}", DeleteProject).RequireAuthorization(AuthConstants.CanManage);

        var settings = api.MapGroup("/settings");
        settings.MapGet("/", async (SoluremantDbContext db, CancellationToken ct) =>
            await db.ApplicationSettings.OrderBy(x => x.Key).ToListAsync(ct));
        settings.MapPut("/{key}", async (string key, SettingRequest request, SoluremantDbContext db, CancellationToken ct) =>
        {
            var setting = await db.ApplicationSettings.FirstOrDefaultAsync(x => x.Key == key, ct);
            if (setting is null) return EndpointHelpers.NotFoundProblem("La configuracion no existe.");
            setting.Update(request.Value);
            await db.SaveChangesAsync(ct);
            return Results.Ok(setting);
        }).RequireAuthorization(AuthConstants.CanAdminister);

        return app;
    }

    private static async Task<object> Dashboard(SoluremantDbContext db, CancellationToken ct)
    {
        var activeProjects = await db.Projects.CountAsync(x => x.Status == ProjectStatus.Planned || x.Status == ProjectStatus.InProgress, ct);
        var draftEstimates = await db.Estimates.CountAsync(x => x.Status == EstimateStatus.Draft, ct);
        var sentEstimates = await db.Estimates.CountAsync(x => x.Status == EstimateStatus.Sent, ct);
        var recent = await db.Estimates.Include(x => x.Customer)
            .OrderByDescending(x => x.CreatedAt)
            .Take(5)
            .Select(x => new EstimateListItem(x.Id, x.EstimateNumber, x.Revision, x.Title, x.Customer!.DisplayName, x.Status, x.DirectCost, x.FinalPrice, x.UpdatedAt))
            .ToListAsync(ct);
        return new { activeProjects, draftEstimates, sentEstimates, recentEstimates = recent };
    }

    private static async Task<PagedResponse<Customer>> ListCustomers(string? search, bool? active, int? page, int? pageSize, SoluremantDbContext db, CancellationToken ct)
    {
        var pageValue = Math.Max(page ?? 1, 1);
        var pageSizeValue = Math.Clamp((pageSize is null or <= 0) ? 20 : pageSize.Value, 1, 100);
        var query = db.Customers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.DisplayName.Contains(search) || (x.DocumentNumber != null && x.DocumentNumber.Contains(search)));
        if (active.HasValue) query = query.Where(x => x.Active == active);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.DisplayName).Skip((pageValue - 1) * pageSizeValue).Take(pageSizeValue).ToListAsync(ct);
        return new(items, pageValue, pageSizeValue, total);
    }

    private static async Task<IResult> GetCustomer(Guid id, SoluremantDbContext db, CancellationToken ct) =>
        await db.Customers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) is { } item ? Results.Ok(item) : EndpointHelpers.NotFoundProblem("El cliente no existe.");

    private static async Task<IResult> CreateCustomer(CustomerRequest request, SoluremantDbContext db, CancellationToken ct)
    {
        var customer = new Customer(request.Type, request.DisplayName, request.DocumentNumber, request.Email, request.Telephone, request.Address, request.Notes);
        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/customers/{customer.Id}", customer);
    }

    private static async Task<IResult> UpdateCustomer(Guid id, CustomerRequest request, SoluremantDbContext db, CancellationToken ct)
    {
        var customer = await db.Customers.FindAsync([id], ct);
        if (customer is null) return EndpointHelpers.NotFoundProblem("El cliente no existe.");
        customer.Update(request.DisplayName, request.DocumentNumber, request.Email, request.Telephone, request.Address, request.Notes);
        await db.SaveChangesAsync(ct);
        return Results.Ok(customer);
    }

    private static async Task<IResult> DeleteCustomer(Guid id, SoluremantDbContext db, CancellationToken ct)
    {
        var customer = await db.Customers.FindAsync([id], ct);
        if (customer is null) return EndpointHelpers.NotFoundProblem("El cliente no existe.");
        customer.Deactivate();
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<PagedResponse<Worker>> ListWorkers(string? search, bool? active, int? page, int? pageSize, SoluremantDbContext db, CancellationToken ct)
    {
        var pageValue = Math.Max(page ?? 1, 1);
        var pageSizeValue = Math.Clamp((pageSize is null or <= 0) ? 20 : pageSize.Value, 1, 100);
        var query = db.Workers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Name.Contains(search) || x.Specialty.Contains(search));
        if (active.HasValue) query = query.Where(x => x.Active == active);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.Name).Skip((pageValue - 1) * pageSizeValue).Take(pageSizeValue).ToListAsync(ct);
        return new(items, pageValue, pageSizeValue, total);
    }

    private static async Task<IResult> GetWorker(Guid id, SoluremantDbContext db, CancellationToken ct) =>
        await db.Workers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) is { } item ? Results.Ok(item) : EndpointHelpers.NotFoundProblem("El trabajador no existe.");

    private static async Task<IResult> CreateWorker(WorkerRequest r, SoluremantDbContext db, CancellationToken ct)
    {
        var item = new Worker(r.Name, r.Specialty, r.DefaultPaymentBasis, r.DefaultHourlyCost, r.DefaultDailyCost, r.DefaultTransportationMode, r.DefaultTransportationFare, r.Telephone, r.Notes);
        db.Workers.Add(item);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/workers/{item.Id}", item);
    }

    private static async Task<IResult> UpdateWorker(Guid id, WorkerRequest r, SoluremantDbContext db, CancellationToken ct)
    {
        var item = await db.Workers.FindAsync([id], ct);
        if (item is null) return EndpointHelpers.NotFoundProblem("El trabajador no existe.");
        item.Update(r.Name, r.Specialty, r.DefaultPaymentBasis, r.DefaultHourlyCost, r.DefaultDailyCost, r.DefaultTransportationMode, r.DefaultTransportationFare, r.Telephone, r.Notes);
        await db.SaveChangesAsync(ct);
        return Results.Ok(item);
    }

    private static async Task<IResult> DeleteWorker(Guid id, SoluremantDbContext db, CancellationToken ct)
    {
        var item = await db.Workers.FindAsync([id], ct);
        if (item is null) return EndpointHelpers.NotFoundProblem("El trabajador no existe.");
        item.Deactivate();
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<PagedResponse<Material>> ListMaterials(string? search, bool? active, int? page, int? pageSize, SoluremantDbContext db, CancellationToken ct)
    {
        var pageValue = Math.Max(page ?? 1, 1);
        var pageSizeValue = Math.Clamp((pageSize is null or <= 0) ? 20 : pageSize.Value, 1, 100);
        var query = db.Materials.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Name.Contains(search) || x.UnitOfMeasure.Contains(search));
        if (active.HasValue) query = query.Where(x => x.Active == active);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.Name).Skip((pageValue - 1) * pageSizeValue).Take(pageSizeValue).ToListAsync(ct);
        return new(items, pageValue, pageSizeValue, total);
    }

    private static async Task<IResult> GetMaterial(Guid id, SoluremantDbContext db, CancellationToken ct) =>
        await db.Materials.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) is { } item ? Results.Ok(item) : EndpointHelpers.NotFoundProblem("El material no existe.");

    private static async Task<IResult> CreateMaterial(MaterialRequest r, SoluremantDbContext db, CancellationToken ct)
    {
        var item = new Material(r.Name, r.UnitOfMeasure, r.DefaultUnitCost, r.Description, r.PreferredSupplier, r.Notes);
        db.Materials.Add(item);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/materials/{item.Id}", item);
    }

    private static async Task<IResult> UpdateMaterial(Guid id, MaterialRequest r, SoluremantDbContext db, CancellationToken ct)
    {
        var item = await db.Materials.FindAsync([id], ct);
        if (item is null) return EndpointHelpers.NotFoundProblem("El material no existe.");
        item.Update(r.Name, r.UnitOfMeasure, r.DefaultUnitCost, r.Description, r.PreferredSupplier, r.Notes);
        await db.SaveChangesAsync(ct);
        return Results.Ok(item);
    }

    private static async Task<IResult> DeleteMaterial(Guid id, SoluremantDbContext db, CancellationToken ct)
    {
        var item = await db.Materials.FindAsync([id], ct);
        if (item is null) return EndpointHelpers.NotFoundProblem("El material no existe.");
        item.Deactivate();
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<PagedResponse<DomainTool>> ListTools(string? search, bool? active, int? page, int? pageSize, SoluremantDbContext db, CancellationToken ct)
    {
        var pageValue = Math.Max(page ?? 1, 1);
        var pageSizeValue = Math.Clamp((pageSize is null or <= 0) ? 20 : pageSize.Value, 1, 100);
        var query = db.Tools.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Name.Contains(search));
        if (active.HasValue) query = query.Where(x => x.Active == active);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.Name).Skip((pageValue - 1) * pageSizeValue).Take(pageSizeValue).ToListAsync(ct);
        return new(items, pageValue, pageSizeValue, total);
    }

    private static async Task<IResult> GetTool(Guid id, SoluremantDbContext db, CancellationToken ct) =>
        await db.Tools.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) is { } item ? Results.Ok(item) : EndpointHelpers.NotFoundProblem("La herramienta no existe.");

    private static async Task<IResult> CreateTool(ToolRequest r, SoluremantDbContext db, CancellationToken ct)
    {
        var item = new DomainTool(r.Name, r.OwnershipType, r.DefaultCostMethod, r.DefaultHourlyCost, r.DefaultDailyCost, r.DefaultFixedCost, r.QuantityAvailable, r.Description, r.PurchaseCost, r.Notes);
        db.Tools.Add(item);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/tools/{item.Id}", item);
    }

    private static async Task<IResult> UpdateTool(Guid id, ToolRequest r, SoluremantDbContext db, CancellationToken ct)
    {
        var item = await db.Tools.FindAsync([id], ct);
        if (item is null) return EndpointHelpers.NotFoundProblem("La herramienta no existe.");
        item.Update(r.Name, r.OwnershipType, r.DefaultCostMethod, r.DefaultHourlyCost, r.DefaultDailyCost, r.DefaultFixedCost, r.QuantityAvailable, r.Description, r.PurchaseCost, r.Notes);
        await db.SaveChangesAsync(ct);
        return Results.Ok(item);
    }

    private static async Task<IResult> DeleteTool(Guid id, SoluremantDbContext db, CancellationToken ct)
    {
        var item = await db.Tools.FindAsync([id], ct);
        if (item is null) return EndpointHelpers.NotFoundProblem("La herramienta no existe.");
        item.Deactivate();
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<PagedResponse<object>> ListProjects(string? search, ProjectStatus? status, int? page, int? pageSize, SoluremantDbContext db, CancellationToken ct)
    {
        var pageValue = Math.Max(page ?? 1, 1);
        var pageSizeValue = Math.Clamp((pageSize is null or <= 0) ? 20 : pageSize.Value, 1, 100);
        IQueryable<Project> query = db.Projects.AsNoTracking().Include(x => x.Customer);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Name.Contains(search) || x.ProjectNumber.Contains(search));
        if (status.HasValue) query = query.Where(x => x.Status == status);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt)
            .Skip((pageValue - 1) * pageSizeValue).Take(pageSizeValue)
            .Select(x => new { x.Id, x.ProjectNumber, x.Name, x.CustomerId, Customer = x.Customer!.DisplayName, x.Description, x.Status, x.PlannedStartDate, x.PlannedEndDate, x.Location, x.Notes })
            .ToListAsync<object>(ct);
        return new(items, pageValue, pageSizeValue, total);
    }

    private static async Task<IResult> GetProject(Guid id, SoluremantDbContext db, CancellationToken ct) =>
        await db.Projects.AsNoTracking().Include(x => x.Customer).FirstOrDefaultAsync(x => x.Id == id, ct) is { } item ? Results.Ok(item) : EndpointHelpers.NotFoundProblem("El proyecto no existe.");

    private static async Task<IResult> CreateProject(ProjectRequest r, HttpContext http, SoluremantDbContext db, CancellationToken ct)
    {
        if (!await db.Customers.AnyAsync(x => x.Id == r.CustomerId, ct)) return EndpointHelpers.ValidationProblem("El cliente seleccionado no existe.");
        var number = $"PRO-{DateTime.UtcNow.Year}-{await db.Projects.CountAsync(ct) + 1:000000}";
        var item = new Project(number, r.Name, r.CustomerId, r.Description, r.Location, r.PlannedStartDate, r.PlannedEndDate, r.Notes, http.CurrentUser());
        item.Update(r.Name, r.Description, r.Location, r.PlannedStartDate, r.PlannedEndDate, r.Status, r.Notes, http.CurrentUser());
        db.Projects.Add(item);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/projects/{item.Id}", item);
    }

    private static async Task<IResult> UpdateProject(Guid id, ProjectRequest r, HttpContext http, SoluremantDbContext db, CancellationToken ct)
    {
        var item = await db.Projects.FindAsync([id], ct);
        if (item is null) return EndpointHelpers.NotFoundProblem("El proyecto no existe.");
        item.Update(r.Name, r.Description, r.Location, r.PlannedStartDate, r.PlannedEndDate, r.Status, r.Notes, http.CurrentUser());
        await db.SaveChangesAsync(ct);
        return Results.Ok(item);
    }

    private static async Task<IResult> DeleteProject(Guid id, SoluremantDbContext db, CancellationToken ct)
    {
        var item = await db.Projects.FindAsync([id], ct);
        if (item is null) return EndpointHelpers.NotFoundProblem("El proyecto no existe.");
        db.Projects.Remove(item);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }
}

public sealed record SettingRequest(string Value);
