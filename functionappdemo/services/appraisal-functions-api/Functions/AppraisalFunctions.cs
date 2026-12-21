using System.Text.Json;
using System.Text.Json.Serialization;
using AppraisalFunctions.Errors;
using AppraisalFunctions.Models;
using AppraisalFunctions.Services;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AppraisalFunctions.Functions;

public static class AppraisalFunctions
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    [Function("SubmitAppraisal")]
    public static Task<IActionResult> SubmitAppraisal(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "appraisals")] HttpRequest request,
        FunctionContext context)
    {
        var services = context.InstanceServices;
        return HandleSubmissionAsync(
            request,
            services.GetRequiredService<IValidator<AppraisalSubmission>>(),
            services.GetRequiredService<IAppraisalSubmissionService>(),
            services.GetRequiredService<ILoggerFactory>().CreateLogger("SubmitAppraisal"),
            request.HttpContext.RequestAborted);
    }

    [Function("Health")]
    public static IActionResult Health(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "health")] HttpRequest request,
        FunctionContext context)
    {
        var isHealthy = context.InstanceServices.GetService<IAppraisalSubmissionService>() is not null;
        return CreateHealthResult(isHealthy);
    }

    internal static async Task<IActionResult> HandleSubmissionAsync(
        HttpRequest request,
        IValidator<AppraisalSubmission> validator,
        IAppraisalSubmissionService submissionService,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        try
        {
            using var document = await JsonDocument.ParseAsync(
                request.Body,
                cancellationToken: cancellationToken);
            if (document.RootElement.ValueKind == JsonValueKind.Null)
            {
                return ErrorResult(
                    StatusCodes.Status400BadRequest,
                    ApiErrorCode.InvalidJson,
                    "Request body must contain a JSON object.");
            }

            AppraisalSubmission? submission;
            try
            {
                submission = document.RootElement.Deserialize<AppraisalSubmission>(JsonOptions);
            }
            catch (JsonException)
            {
                return ErrorResult(
                    StatusCodes.Status422UnprocessableEntity,
                    ApiErrorCode.ValidationError,
                    "Request body fails validation.");
            }

            if (submission is null)
            {
                return ErrorResult(
                    StatusCodes.Status400BadRequest,
                    ApiErrorCode.InvalidJson,
                    "Request body must contain a JSON object.");
            }

            var validation = await validator.ValidateAsync(submission, cancellationToken);
            if (!validation.IsValid)
            {
                return ErrorResult(
                    StatusCodes.Status422UnprocessableEntity,
                    ApiErrorCode.ValidationError,
                    "Request body fails validation.");
            }

            var receipt = await submissionService.SubmitAsync(submission, cancellationToken);
            logger.LogInformation(
                "Appraisal submission accepted with ID {SubmissionId}",
                receipt.SubmissionId);
            return JsonResult(receipt, StatusCodes.Status200OK);
        }
        catch (JsonException)
        {
            return ErrorResult(
                StatusCodes.Status400BadRequest,
                ApiErrorCode.InvalidJson,
                "Request body must be valid JSON.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(
                "Appraisal submission failed unexpectedly with exception type {ExceptionType}",
                exception.GetType().Name);
            return ErrorResult(
                StatusCodes.Status500InternalServerError,
                ApiErrorCode.InternalError,
                "An unexpected error occurred.");
        }
    }

    internal static IActionResult CreateHealthResult(bool isHealthy)
    {
        var status = isHealthy ? "healthy" : "unhealthy";
        var body = new
        {
            status,
            services = new Dictionary<string, string>
            {
                ["appraisalSubmission"] = status
            }
        };

        return JsonResult(
            body,
            isHealthy ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
    }

    private static IActionResult ErrorResult(int statusCode, ApiErrorCode code, string message) =>
        JsonResult(new ApiErrorResponse(new ApiError(code, message)), statusCode);

    private static JsonResult JsonResult(object value, int statusCode) =>
        new(value, JsonOptions) { StatusCode = statusCode };

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.Strict
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper));
        return options;
    }
}
