using System.Globalization;
using AppraisalFunctions.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace AppraisalFunctions.Functions;

/// <summary>
/// Small second example: HTTP clock (offset from UTC) and a one-minute timer heartbeat.
/// </summary>
public static class ClockFunctions
{
    private const double DefaultOffsetHours = 5.5;

    [Function("Clock")]
    public static IActionResult Clock(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "clock")] HttpRequest request) =>
        HandleClock(request.Query["hours"].FirstOrDefault(), DateTimeOffset.UtcNow);

    [Function("Heartbeat")]
    public static void Heartbeat(
        [TimerTrigger("0 * * * * *")] TimerInfo timer,
        FunctionContext context)
    {
        var logger = context.GetLogger("Heartbeat");
        logger.LogInformation(
            "Heartbeat at {Utc}. PastDue={PastDue}. Next={Next}",
            DateTimeOffset.UtcNow,
            timer.IsPastDue,
            timer.ScheduleStatus?.Next);
    }

    internal static IActionResult HandleClock(string? hoursText, DateTimeOffset utcNow)
    {
        var hours = DefaultOffsetHours;
        if (!string.IsNullOrWhiteSpace(hoursText))
        {
            if (!double.TryParse(hoursText, NumberStyles.Float, CultureInfo.InvariantCulture, out hours)
                || hours < -12 || hours > 14)
            {
                return new JsonResult(
                    new ApiErrorResponse(
                        new ApiError(
                            ApiErrorCode.ValidationError,
                            "hours must be a number between -12 and 14.")))
                {
                    StatusCode = StatusCodes.Status400BadRequest
                };
            }
        }

        var local = utcNow.ToOffset(TimeSpan.FromHours(hours));
        var result = new ClockResult(
            utcNow,
            hours,
            local,
            hours == DefaultOffsetHours ? "IST" : FormattableString.Invariant($"UTC{hours:+0.#;-0.#}"),
            local.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday,
            local.DayOfWeek.ToString());

        return new JsonResult(result) { StatusCode = StatusCodes.Status200OK };
    }

    internal sealed record ClockResult(
        DateTimeOffset Utc,
        double OffsetHours,
        DateTimeOffset Local,
        string TimeZoneLabel,
        bool IsWeekend,
        string DayOfWeek);
}
