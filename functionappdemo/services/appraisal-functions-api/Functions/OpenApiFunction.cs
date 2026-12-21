using AppraisalFunctions.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AppraisalFunctions.Functions;

public static class OpenApiFunction
{
    [Function("OpenApi")]
    public static async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "openapi.yaml")] HttpRequest request,
        FunctionContext context)
    {
        var logger = context.InstanceServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger("OpenApi");
        var path = Path.Combine(AppContext.BaseDirectory, "openapi", "appraisal-api.yaml");

        try
        {
            var specification = await File.ReadAllTextAsync(
                path,
                request.HttpContext.RequestAborted);
            return new ContentResult
            {
                Content = specification,
                ContentType = "application/yaml",
                StatusCode = StatusCodes.Status200OK
            };
        }
        catch (IOException exception)
        {
            logger.LogError(exception, "OpenAPI document could not be read.");
            return new JsonResult(
                new ApiErrorResponse(new ApiError(
                    ApiErrorCode.InternalError,
                    "The API contract is temporarily unavailable.")))
            {
                StatusCode = StatusCodes.Status500InternalServerError
            };
        }
    }
}
