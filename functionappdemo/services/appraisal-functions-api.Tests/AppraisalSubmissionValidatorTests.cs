using AppraisalFunctions.Models;
using AppraisalFunctions.Validation;
using Shouldly;
using Xunit;

namespace AppraisalFunctions.Tests;

public sealed class AppraisalSubmissionValidatorTests
{
    private readonly AppraisalSubmissionValidator _validator = new();

    [Fact]
    public async Task Valid_submission_passes_validation()
    {
        var result = await _validator.ValidateAsync(ValidSubmission());

        result.Errors.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("", "EmployeeId")]
    [InlineData("", "EmployeeName")]
    [InlineData("", "ManagerName")]
    [InlineData("", "ReviewPeriod")]
    public async Task Required_fields_must_not_be_empty(string value, string propertyName)
    {
        var submission = ValidSubmission() with
        {
            EmployeeId = propertyName == "EmployeeId" ? value : "E-1042",
            EmployeeName = propertyName == "EmployeeName" ? value : "Taylor Employee",
            ManagerName = propertyName == "ManagerName" ? value : "Morgan Manager",
            ReviewPeriod = propertyName == "ReviewPeriod" ? value : "FY2026"
        };

        var result = await _validator.ValidateAsync(submission);
        result.Errors.ShouldContain(error => error.PropertyName == propertyName);
    }

    [Theory]
    [InlineData(nameof(AppraisalSubmission.EmployeeId), 64)]
    [InlineData(nameof(AppraisalSubmission.EmployeeName), 120)]
    [InlineData(nameof(AppraisalSubmission.ManagerName), 120)]
    [InlineData(nameof(AppraisalSubmission.ReviewPeriod), 40)]
    public async Task Text_fields_enforce_maximum_lengths(string propertyName, int maximumLength)
    {
        var atLimit = WithTextValue(ValidSubmission(), propertyName, new string('x', maximumLength));
        var overLimit = WithTextValue(ValidSubmission(), propertyName, new string('x', maximumLength + 1));

        (await _validator.ValidateAsync(atLimit)).Errors.ShouldBeEmpty();
        (await _validator.ValidateAsync(overLimit)).Errors
            .ShouldContain(error => error.PropertyName == propertyName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task Rating_must_be_between_one_and_five(int rating)
    {
        var result = await _validator.ValidateAsync(ValidSubmission() with { Rating = rating });
        result.Errors.ShouldContain(error => error.PropertyName == nameof(AppraisalSubmission.Rating));
    }

    [Fact]
    public async Task Comments_have_a_maximum_length()
    {
        var result = await _validator.ValidateAsync(ValidSubmission() with { Comments = new string('x', 2001) });
        result.Errors.ShouldContain(error => error.PropertyName == nameof(AppraisalSubmission.Comments));
    }

    private static AppraisalSubmission ValidSubmission() =>
        new("E-1042", "Taylor Employee", "Morgan Manager", "FY2026", 4, "Strong progress.");

    private static AppraisalSubmission WithTextValue(
        AppraisalSubmission submission,
        string propertyName,
        string value) =>
        propertyName switch
        {
            nameof(AppraisalSubmission.EmployeeId) => submission with { EmployeeId = value },
            nameof(AppraisalSubmission.EmployeeName) => submission with { EmployeeName = value },
            nameof(AppraisalSubmission.ManagerName) => submission with { ManagerName = value },
            nameof(AppraisalSubmission.ReviewPeriod) => submission with { ReviewPeriod = value },
            _ => throw new ArgumentOutOfRangeException(nameof(propertyName))
        };
}
