using AppraisalFunctions.Models;
using AppraisalFunctions.Services;
using Shouldly;
using Xunit;

namespace AppraisalFunctions.Tests;

public sealed class AppraisalSubmissionServiceTests
{
    [Fact]
    public async Task Submission_returns_an_in_memory_receipt()
    {
        var service = new AppraisalSubmissionService();
        var before = DateTimeOffset.UtcNow;

        var receipt = await service.SubmitAsync(
            new AppraisalSubmission("E-1042", "Taylor Employee", "Morgan Manager", "FY2026", 4, null),
            CancellationToken.None);

        receipt.SubmissionId.ShouldNotBe(Guid.Empty);
        receipt.Status.ShouldBe("received");
        receipt.ReceivedAt.ShouldBeGreaterThanOrEqualTo(before);
        receipt.ReceivedAt.ShouldBeLessThanOrEqualTo(DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Submission_honors_cancellation()
    {
        var service = new AppraisalSubmissionService();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() =>
            service.SubmitAsync(
                new AppraisalSubmission("E-1042", "Taylor Employee", "Morgan Manager", "FY2026", 4, null),
                cancellation.Token));
    }
}
