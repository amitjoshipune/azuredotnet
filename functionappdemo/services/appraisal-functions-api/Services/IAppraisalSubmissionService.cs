using AppraisalFunctions.Models;

namespace AppraisalFunctions.Services;

/// <summary>Application boundary for accepting appraisal submissions.</summary>
public interface IAppraisalSubmissionService
{
    Task<AppraisalReceipt> SubmitAsync(
        AppraisalSubmission submission,
        CancellationToken cancellationToken);
}
