using System.Text;
using System.Text.Json;
using AppraisalFunctions.Errors;
using AppraisalFunctions.Functions;
using AppraisalFunctions.Models;
using AppraisalFunctions.Services;
using AppraisalFunctions.Validation;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using Xunit;

namespace AppraisalFunctions.Tests;

public sealed class AppraisalFunctionsTests
{
    private static readonly IValidator<AppraisalSubmission> Validator = new AppraisalSubmissionValidator();

    [Fact]
    public async Task Valid_submission_returns_receipt_with_success_status()
    {
        var service = Substitute.For<IAppraisalSubmissionService>();
        var receipt = new AppraisalReceipt(Guid.NewGuid(), "received", DateTimeOffset.UtcNow);
        service.SubmitAsync(Arg.Any<AppraisalSubmission>(), Arg.Any<CancellationToken>())
            .Returns(receipt);

        var result = await HandleAsync(
            """{"employeeId":"E-1042","employeeName":"Taylor Employee","managerName":"Morgan Manager","reviewPeriod":"FY2026","rating":4,"comments":"Strong progress."}""",
            service);

        result.StatusCode.ShouldBe(StatusCodes.Status200OK);
        var body = result.Value.ShouldBeOfType<AppraisalReceipt>();
        body.ShouldBe(receipt);
        var json = Serialize(result);
        json.ShouldContain($"\"submissionId\":\"{receipt.SubmissionId}\"");
        json.ShouldContain("\"status\":\"received\"");
        json.ShouldContain("\"receivedAt\":");
        await service.Received(1).SubmitAsync(
            Arg.Is<AppraisalSubmission>(submission =>
                submission.EmployeeId == "E-1042" && submission.Rating == 4),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Invalid_submission_returns_422_and_does_not_call_service()
    {
        var service = Substitute.For<IAppraisalSubmissionService>();

        var result = await HandleAsync(
            """{"employeeId":"","employeeName":"Taylor Employee","managerName":"Morgan Manager","reviewPeriod":"FY2026","rating":9,"comments":null}""",
            service);

        result.StatusCode.ShouldBe(StatusCodes.Status422UnprocessableEntity);
        ErrorFrom(result).Code.ShouldBe(ApiErrorCode.ValidationError);
        ErrorFrom(result).Details.ShouldBeNull();
        Serialize(result).ShouldContain("\"error\":{\"code\":\"VALIDATION_ERROR\",\"message\":\"Request body fails validation.\",\"details\":null}");
        await service.DidNotReceive().SubmitAsync(
            Arg.Any<AppraisalSubmission>(),
            Arg.Any<CancellationToken>());
        Serialize(result).ShouldContain("\"code\":\"VALIDATION_ERROR\"");
    }

    [Fact]
    public async Task Valid_json_with_a_wrong_field_type_returns_422()
    {
        var service = Substitute.For<IAppraisalSubmissionService>();

        var result = await HandleAsync(
            """{"employeeId":"E-1042","employeeName":"Taylor Employee","managerName":"Morgan Manager","reviewPeriod":"FY2026","rating":"4"}""",
            service);

        result.StatusCode.ShouldBe(StatusCodes.Status422UnprocessableEntity);
        ErrorFrom(result).Code.ShouldBe(ApiErrorCode.ValidationError);
        await service.DidNotReceive().SubmitAsync(
            Arg.Any<AppraisalSubmission>(),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("{")]
    [InlineData("")]
    [InlineData("null")]
    public async Task Malformed_or_empty_body_returns_400(string body)
    {
        var service = Substitute.For<IAppraisalSubmissionService>();

        var result = await HandleAsync(body, service);

        result.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        ErrorFrom(result).Code.ShouldBe(ApiErrorCode.InvalidJson);
        Serialize(result).ShouldContain("\"code\":\"INVALID_JSON\"");
        await service.DidNotReceive().SubmitAsync(
            Arg.Any<AppraisalSubmission>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Unexpected_service_error_returns_generic_500_without_submission_details()
    {
        var service = Substitute.For<IAppraisalSubmissionService>();
        service.SubmitAsync(Arg.Any<AppraisalSubmission>(), Arg.Any<CancellationToken>())
            .Returns<AppraisalReceipt>(_ => throw new InvalidOperationException("private employee data"));

        var result = await HandleAsync(
            """{"employeeId":"E-1042","employeeName":"Taylor Employee","managerName":"Morgan Manager","reviewPeriod":"FY2026","rating":4,"comments":"Private comment."}""",
            service);

        result.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
        ErrorFrom(result).Code.ShouldBe(ApiErrorCode.InternalError);
        Serialize(result).ShouldNotContain("private employee data");
        Serialize(result).ShouldNotContain("Private comment");
    }

    [Theory]
    [InlineData(true, StatusCodes.Status200OK, "healthy")]
    [InlineData(false, StatusCodes.Status503ServiceUnavailable, "unhealthy")]
    public void Health_response_reflects_application_health(bool isHealthy, int expectedStatus, string status)
    {
        var result = global::AppraisalFunctions.Functions.AppraisalFunctions
            .CreateHealthResult(isHealthy)
            .ShouldBeOfType<JsonResult>();

        result.StatusCode.ShouldBe(expectedStatus);
        var json = Serialize(result);
        json.ShouldContain($"\"status\":\"{status}\"");
        json.ShouldContain($"\"appraisalSubmission\":\"{status}\"");
    }

    private static async Task<JsonResult> HandleAsync(string body, IAppraisalSubmissionService service)
    {
        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
        context.Request.ContentType = "application/json";
        var result = await global::AppraisalFunctions.Functions.AppraisalFunctions.HandleSubmissionAsync(
            context.Request,
            Validator,
            service,
            Substitute.For<ILogger>(),
            context.RequestAborted);

        return result.ShouldBeOfType<JsonResult>();
    }

    private static ApiError ErrorFrom(JsonResult result) =>
        result.Value.ShouldBeOfType<ApiErrorResponse>().Error;

    private static string Serialize(JsonResult result)
    {
        var options = result.SerializerSettings.ShouldBeOfType<JsonSerializerOptions>();
        return JsonSerializer.Serialize(result.Value, options);
    }
}
