using AppraisalFunctions.Models;

namespace AppraisalFunctions.Services;

/// <summary>Accepts submissions without persisting appraisal or employee details.</summary>
public sealed class AppraisalSubmissionService : IAppraisalSubmissionService
{
    public Task<AppraisalReceipt> SubmitAsync(
        AppraisalSubmission submission,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(submission);
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(new AppraisalReceipt(
            Guid.NewGuid(),
            "received",
            DateTimeOffset.UtcNow));
    }
}
