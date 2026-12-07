using ClassLib.Model;
using Xunit;

namespace BorumProjektstyring.Tests;

public sealed class TimeLogValidationTests
{
    [Theory]
    [InlineData(TimeLog.RegularType, false)]
    [InlineData(TimeLog.ExtraType, true)]
    public void Validate_AllowsValidTimeLog(string type, bool isOverTime)
    {
        var timeLog = ValidTimeLog(type, isOverTime);

        timeLog.Validate();
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(10, 0)]
    [InlineData(10, -1)]
    public void Validate_RejectsNonPositiveIds(int userId, int taskId)
    {
        var timeLog = ValidTimeLog();
        timeLog.UserId = userId;
        timeLog.TaskId = taskId;

        Assert.Throws<ArgumentException>(() => timeLog.Validate());
    }

    [Fact]
    public void Validate_RejectsDefaultDate()
    {
        var timeLog = ValidTimeLog();
        timeLog.Date = default;

        Assert.Throws<ArgumentException>(() => timeLog.Validate());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(24)]
    public void Validate_AllowsHoursAtAllowedRangeBoundaries(decimal hours)
    {
        var timeLog = ValidTimeLog();
        timeLog.Hours = hours;

        timeLog.Validate();
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(24.01)]
    public void Validate_RejectsHoursOutsideAllowedRange(decimal hours)
    {
        var timeLog = ValidTimeLog();
        timeLog.Hours = hours;

        Assert.Throws<ArgumentException>(() => timeLog.Validate());
    }

    [Fact]
    public void Validate_RejectsUnknownType()
    {
        var timeLog = ValidTimeLog();
        timeLog.Type = "Unknown";

        Assert.Throws<ArgumentException>(() => timeLog.Validate());
    }

    [Fact]
    public void Validate_RejectsMismatchedOvertimeFlag()
    {
        var timeLog = ValidTimeLog(TimeLog.RegularType, isOverTime: true);

        Assert.Throws<ArgumentException>(() => timeLog.Validate());
    }

    private static TimeLog ValidTimeLog(string type = TimeLog.RegularType, bool isOverTime = false) => new()
    {
        UserId = 42,
        TaskId = 10,
        Date = new DateTime(2025, 1, 2),
        Hours = 7.5m,
        Type = type,
        IsOverTime = isOverTime
    };
}
