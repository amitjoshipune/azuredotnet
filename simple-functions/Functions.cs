using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace SimpleFunctions;

public static class Functions
{
    [Function("Clock")]
    public static IActionResult Clock(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "clock")] HttpRequest request)
    {
        var hours = 5.5;
        var raw = request.Query["hours"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(raw) && !double.TryParse(raw, out hours))
        {
            return new BadRequestObjectResult(new { error = "hours must be a number, e.g. 5.5" });
        }

        var utc = DateTimeOffset.UtcNow;
        return new OkObjectResult(new
        {
            utc,
            offsetHours = hours,
            local = utc.ToOffset(TimeSpan.FromHours(hours))
        });
    }

    [Function("Double")]
    public static async Task<IActionResult> Double(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "double")] HttpRequest request)
    {
        using var reader = new StreamReader(request.Body);
        var text = (await reader.ReadToEndAsync()).Trim();
        if (!int.TryParse(text, out var n))
        {
            return new BadRequestObjectResult(new { error = "Send a plain integer body, e.g. 7" });
        }

        return new OkObjectResult(new { input = n, doubled = n * 2 });
    }

    [Function("Heartbeat")]
    public static void Heartbeat(
        [TimerTrigger("0 * * * * *")] TimerInfo timer,
        FunctionContext context)
    {
        context.GetLogger("Heartbeat").LogInformation(
            "Heartbeat at {Utc} (pastDue={PastDue})",
            DateTimeOffset.UtcNow,
            timer.IsPastDue);
    }
}
