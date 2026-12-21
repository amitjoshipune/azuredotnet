namespace AppraisalFunctions.Models;

/// <summary>Unpersisted request details accepted for a manager review.</summary>
public sealed record AppraisalSubmission(
    string EmployeeId,
    string EmployeeName,
    string ManagerName,
    string ReviewPeriod,
    int Rating,
    string? Comments);

/// <summary>Receipt returned after the request passes validation.</summary>
public sealed record AppraisalReceipt(
    Guid SubmissionId,
    string Status,
    DateTimeOffset ReceivedAt);
