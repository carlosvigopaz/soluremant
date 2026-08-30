using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace soluremant.Api.Endpoints;

public static class EndpointHelpers
{
    public static ProblemHttpResult NotFoundProblem(string detail) =>
        TypedResults.Problem(new ProblemDetails { Title = "No encontrado", Detail = detail, Status = StatusCodes.Status404NotFound });

    public static ProblemHttpResult ValidationProblem(string detail) =>
        TypedResults.Problem(new ProblemDetails { Title = "Solicitud invalida", Detail = detail, Status = StatusCodes.Status400BadRequest });

    public static string CurrentUser(this HttpContext context) =>
        context.User.Identity?.Name ?? context.User.FindFirst("preferred_username")?.Value ?? "system";
}
