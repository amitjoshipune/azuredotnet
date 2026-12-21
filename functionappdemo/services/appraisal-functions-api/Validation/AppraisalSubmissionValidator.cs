using AppraisalFunctions.Models;
using FluentValidation;

namespace AppraisalFunctions.Validation;

public sealed class AppraisalSubmissionValidator : AbstractValidator<AppraisalSubmission>
{
    public AppraisalSubmissionValidator()
    {
        RuleFor(request => request.EmployeeId)
            .NotEmpty()
            .MaximumLength(64);
        RuleFor(request => request.EmployeeName)
            .NotEmpty()
            .MaximumLength(120);
        RuleFor(request => request.ManagerName)
            .NotEmpty()
            .MaximumLength(120);
        RuleFor(request => request.ReviewPeriod)
            .NotEmpty()
            .MaximumLength(40);
        RuleFor(request => request.Rating)
            .InclusiveBetween(1, 5);
        RuleFor(request => request.Comments)
            .MaximumLength(2000);
    }
}
