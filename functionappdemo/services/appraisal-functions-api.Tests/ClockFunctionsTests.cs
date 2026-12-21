using System.Text.Json;
using AppraisalFunctions.Errors;
using AppraisalFunctions.Functions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Shouldly;
using Xunit;

namespace AppraisalFunctions.Tests;

public sealed class ClockFunctionsTests
{
    [Fact]
    public void Default_clock_uses_ist_offset()
    {
        var utc = new DateTimeOffset(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

        var json = ClockFunctions.HandleClock(null, utc).ShouldBeOfType<JsonResult>();

        json.StatusCode.ShouldBe(StatusCodes.Status200OK);
        var body = json.Value.ShouldBeOfType<ClockFunctions.ClockResult>();
        body.OffsetHours.ShouldBe(5.5);
        body.TimeZoneLabel.ShouldBe("IST");
        body.Local.ShouldBe(utc.ToOffset(TimeSpan.FromHours(5.5)));
        body.IsWeekend.ShouldBe(false);
        body.DayOfWeek.ShouldBe("Monday");
    }

    [Fact]
    public void Custom_offset_is_applied()
    {
        var utc = new DateTimeOffset(2026, 12, 20, 2, 0, 0, TimeSpan.Zero);

        var json = ClockFunctions.HandleClock("-5", utc).ShouldBeOfType<JsonResult>();

        var body = json.Value.ShouldBeOfType<ClockFunctions.ClockResult>();
        body.OffsetHours.ShouldBe(-5);
        body.TimeZoneLabel.ShouldBe("UTC-5");
        body.IsWeekend.ShouldBe(true);
    }

    [Theory]
    [InlineData("99")]
    [InlineData("abc")]
    public void Invalid_hours_returns_400(string hours)
    {
        var json = ClockFunctions.HandleClock(hours, DateTimeOffset.UtcNow).ShouldBeOfType<JsonResult>();

        json.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        var error = json.Value.ShouldBeOfType<ApiErrorResponse>().Error;
        error.Code.ShouldBe(ApiErrorCode.ValidationError);
        JsonSerializer.Serialize(error).ShouldContain("hours must be a number");
    }
}
