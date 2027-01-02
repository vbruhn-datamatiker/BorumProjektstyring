using ClassLib.Interface;
using ClassLib.Model;
using ClassLib.Security;
using System.Security.Claims;
using Xunit;

namespace BorumProjektstyring.Tests;

public sealed class UgeseddelValidatorTests
{
    private static readonly DateTime WeekStart = new(2026, 12, 21);
    private static readonly DateTime WeekEnd = WeekStart.AddDays(6);

    [Fact]
    public void GetCurrentUserId_ReturnsParsedUserIdFromClaims()
    {
        var validator = CreateValidator();
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "42")]));

        var userId = validator.GetCurrentUserId(user);

        Assert.Equal(42, userId);
    }

    [Fact]
    public void GetCurrentUserId_ThrowsWhenClaimIsMissingOrInvalid()
    {
        var validator = CreateValidator();
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "abc")]));

        Assert.Throws<InvalidOperationException>(() => validator.GetCurrentUserId(user));
    }

    [Fact]
    public void ValidateWeek_ReturnsValidWeekDatesForValidIsoWeek()
    {
        var validator = CreateValidator();

        var result = validator.ValidateWeek(2026, 52);

        Assert.True(result.IsValid);
        Assert.Null(result.ErrorMessage);
        Assert.Equal(2026, result.Year);
        Assert.Equal(52, result.Week);
        Assert.Equal(WeekStart, result.WeekStart);
        Assert.Equal(WeekEnd, result.WeekEnd);
        Assert.Equal(7, result.WeekDates.Count);
    }

    [Fact]
    public void ValidateWeek_FallsBackToReferenceDateAndMarksInvalidWhenWeekOutOfRange()
    {
        var validator = CreateValidator();
        var referenceDate = new DateTime(2026, 12, 23);

        var result = validator.ValidateWeek(2026, 99, referenceDate);

        Assert.False(result.IsValid);
        Assert.Equal(UgeseddelValidator.InvalidWeekErrorMessage, result.ErrorMessage);
        Assert.Equal(2026, result.Year);
        Assert.Equal(52, result.Week);
    }

    [Fact]
    public void TryValidateTaskForWeek_RejectsMissingOrNonPositiveTaskId()
    {
        var validator = CreateValidator();

        var ok = validator.TryValidateTaskForWeek(0, WeekStart, WeekEnd, out _, out var error);

        Assert.False(ok);
        Assert.Equal("Vælg en opgave før du tilføjer.", error);
    }

    [Fact]
    public void TryValidateTaskForWeek_RejectsTaskOutsideSelectedWeek()
    {
        var validator = CreateValidator(tasks: [CreateTask(10, WeekEnd.AddDays(1), null)]);

        var ok = validator.TryValidateTaskForWeek(10, WeekStart, WeekEnd, out _, out var error);

        Assert.False(ok);
        Assert.Equal("Opgaven kan ikke bruges i den valgte uge.", error);
    }

    [Fact]
    public void TryValidateTaskForWeek_AcceptsAvailableTask()
    {
        var validator = CreateValidator(tasks: [CreateTask(10, WeekStart, WeekEnd)]);

        var ok = validator.TryValidateTaskForWeek(10, WeekStart, WeekEnd, out var taskId, out var error);

        Assert.True(ok);
        Assert.Equal(10, taskId);
        Assert.Null(error);
    }

    [Fact]
    public void ValidateSubmission_AcceptsValidEntriesNotesAndAbsences()
    {
        var validator = CreateValidator(tasks: [CreateTask(10, WeekStart, WeekEnd)]);
        var entries = new List<TimeEntrySubmission>
        {
            new(10, WeekStart, TimeLog.RegularType, 7.5m),
            new(10, WeekStart, TimeLog.ExtraType, 1.5m)
        };
        var taskNotes = new List<TaskNoteSubmission>
        {
            new(10, WeekStart, "Udført overarbejde")
        };
        var absences = new List<AbsenceSubmission>
        {
            new(WeekStart.AddDays(1), AbsenceTypes.Sickness, "Syg")
        };

        var result = validator.ValidateSubmission(42, WeekStart, WeekEnd, entries, taskNotes, absences);

        Assert.True(result.IsValid);
        Assert.Equal(2, result.ValidEntries.Count);
        Assert.Single(result.ValidAbsences);
        Assert.Single(result.PreparedTaskNotes);
        Assert.Equal(1.5m, result.PreparedTaskNotes[0].ExtraHours);
    }

    [Fact]
    public void ValidateSubmission_RejectsDuplicateTimeEntry()
    {
        var validator = CreateValidator(tasks: [CreateTask(10, WeekStart, WeekEnd)]);
        var entries = new List<TimeEntrySubmission>
        {
            new(10, WeekStart, TimeLog.RegularType, 4m),
            new(10, WeekStart, TimeLog.RegularType, 2m)
        };

        var result = validator.ValidateSubmission(42, WeekStart, WeekEnd, entries, [], []);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Key == string.Empty && e.Message.Contains("gentaget tidsregistrering"));
    }

    [Fact]
    public void ValidateSubmission_RejectsInvalidTimeEntryHoursAndType()
    {
        var validator = CreateValidator(tasks: [CreateTask(10, WeekStart, WeekEnd)]);
        var entries = new List<TimeEntrySubmission>
        {
            new(10, WeekStart, "Unknown", 25m)
        };

        var result = validator.ValidateSubmission(42, WeekStart, WeekEnd, entries, [], []);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Key == "Entries[0].Type");
        Assert.Contains(result.Errors, e => e.Key == "Entries[0].Hours");
        Assert.Contains(result.Errors, e => e.Key == string.Empty && e.Message == "En eller flere tidsregistreringer er ugyldige.");
    }

    [Fact]
    public void ValidateSubmission_FormatsTaskNoteErrorWhenExtraHoursLackDescription()
    {
        var validator = CreateValidator(tasks: [CreateTask(10, WeekStart, WeekEnd, "Tømrer", "Hovedgaden 1")]);
        var entries = new List<TimeEntrySubmission>
        {
            new(10, WeekStart, TimeLog.ExtraType, 2m)
        };
        var taskNotes = new List<TaskNoteSubmission>
        {
            new(10, WeekStart, "")
        };

        var result = validator.ValidateSubmission(42, WeekStart, WeekEnd, entries, taskNotes, []);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            e => e.Key == "TaskNotes[0].Description" &&
                 e.Message.Contains("Tømrer - Hovedgaden 1 OpgaveId: 10"));
    }

    [Fact]
    public void ValidateSubmission_RejectsTaskNoteWhenNoExtraHoursAreRegistered()
    {
        var validator = CreateValidator(tasks: [CreateTask(10, WeekStart, WeekEnd, "Tømrer", "Hovedgaden 1")]);
        var entries = new List<TimeEntrySubmission>
        {
            new(10, WeekStart, TimeLog.RegularType, 7.5m),
            new(10, WeekStart, TimeLog.ExtraType, 0m)
        };
        var taskNotes = new List<TaskNoteSubmission>
        {
            new(10, WeekStart, "Uventet note uden ekstraarbejde")
        };

        var result = validator.ValidateSubmission(42, WeekStart, WeekEnd, entries, taskNotes, []);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            e => e.Key == "TaskNotes[0].Description" &&
                 e.Message.Contains("Der må kun skrives en note til opgaven: Tømrer - Hovedgaden 1 OpgaveId: 10"));
        Assert.Contains(
            result.Errors,
            e => e.Key == string.Empty &&
                 e.Message.Contains("hvis der er registreret ekstraarbejde."));
    }

    [Fact]
    public void ValidateSubmission_AllowsEmptyTaskNoteWhenNoExtraHoursAreRegistered()
    {
        var validator = CreateValidator(tasks: [CreateTask(10, WeekStart, WeekEnd)]);
        var entries = new List<TimeEntrySubmission>
        {
            new(10, WeekStart, TimeLog.RegularType, 7.5m),
            new(10, WeekStart, TimeLog.ExtraType, 0m)
        };
        var taskNotes = new List<TaskNoteSubmission>
        {
            new(10, WeekStart, null)
        };

        var result = validator.ValidateSubmission(42, WeekStart, WeekEnd, entries, taskNotes, []);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void ValidateSubmission_RejectsTaskNoteWithDateOutsideSelectedWeek()
    {
        var validator = CreateValidator(tasks: [CreateTask(10, WeekStart, WeekEnd)]);
        var taskNotes = new List<TaskNoteSubmission>
        {
            new(10, WeekEnd.AddDays(1), null)
        };

        var result = validator.ValidateSubmission(42, WeekStart, WeekEnd, [], taskNotes, []);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            e => e.Key == "TaskNotes[0].Date" &&
                 e.Message.Contains("uden for den valgte uge"));
    }

    [Fact]
    public void ValidateSubmission_RejectsInvalidAbsenceType()
    {
        var validator = CreateValidator(tasks: [CreateTask(10, WeekStart, WeekEnd)]);
        var absences = new List<AbsenceSubmission>
        {
            new(WeekStart, "Other", null)
        };

        var result = validator.ValidateSubmission(42, WeekStart, WeekEnd, [], [], absences);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Key == "Absences[0].Type" && e.Message == "Fraværstypen er ugyldig.");
    }

    [Fact]
    public void ValidateSubmission_RejectsAbsenceOnDateWithWorkedHours()
    {
        var validator = CreateValidator(tasks: [CreateTask(10, WeekStart, WeekEnd)]);
        var entries = new List<TimeEntrySubmission>
        {
            new(10, WeekStart, TimeLog.RegularType, 7.5m)
        };
        var absences = new List<AbsenceSubmission>
        {
            new(WeekStart, AbsenceTypes.Vacation, null)
        };

        var result = validator.ValidateSubmission(42, WeekStart, WeekEnd, entries, [], absences);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Message.Contains("fravær på en dag med arbejdstimer"));
    }

    private static UgeseddelValidator CreateValidator(
        IEnumerable<VwTaskWithInfo>? tasks = null,
        IEnumerable<TimeLog>? timeLogs = null)
    {
        return new UgeseddelValidator(
            new FakeTaskWithInfoRepo(tasks ?? []),
            new FakeTimeLogRepo(timeLogs ?? []));
    }

    private static VwTaskWithInfo CreateTask(
        int taskId,
        DateTime startDate,
        DateTime? endDate,
        string taskType = "Maler",
        string address = "Byvej 1") => new()
        {
            TaskId = taskId,
            TaskStartDate = startDate,
            TaskEndDate = endDate,
            TaskType = taskType,
            LocationAddress = address
        };

    private sealed class FakeTaskWithInfoRepo(IEnumerable<VwTaskWithInfo> tasks) : ITaskWithInfoRepo
    {
        private readonly Dictionary<int, VwTaskWithInfo> _tasks = tasks.ToDictionary(t => t.TaskId);

        public VwTaskWithInfo? GetByTaskId(int taskId) =>
            _tasks.TryGetValue(taskId, out var task) ? task : null;

        public List<VwTaskWithInfo> SearchAvailableForWeek(string? search, DateTime weekStart, DateTime weekEnd) =>
            _tasks.Values.ToList();
    }

    private sealed class FakeTimeLogRepo(IEnumerable<TimeLog> logs) : ITimeLogRepo
    {
        private readonly List<TimeLog> _logs = logs.ToList();

        public List<TimeLog> GetForUserAndDateRange(int userId, DateTime from, DateTime toExclusive) =>
            _logs.Where(l => l.UserId == userId && l.Date >= from && l.Date < toExclusive).ToList();

        public TimeLog Add(TimeLog entity) => throw new NotImplementedException();
        public TimeLog Delete(int id) => throw new NotImplementedException();
        public List<TimeLog> GetAll() => throw new NotImplementedException();
        public TimeLog GetById(int id) => throw new NotImplementedException();
        public TimeLog Update(TimeLog entity, int id) => throw new NotImplementedException();
        public TimeLog? GetByUserId(int userId) => throw new NotImplementedException();
        public List<VwTimeLogWithTaskAndNote> GetViewForUserAndDateRange(int userId, DateTime from, DateTime toExclusive) => throw new NotImplementedException();
        public TimeLog? GetForUserTaskDateAndType(int userId, int taskId, DateTime date, string type) => throw new NotImplementedException();
        public TimeLog Upsert(int userId, int taskId, DateTime date, string type, decimal hours) => throw new NotImplementedException();
        public List<TimeLog> GetTimeLogsByProjectId(int projectId) => throw new NotImplementedException();
        public ClassLib.Model.Task GetTaskByTimeLogId(int timeLogId) => throw new NotImplementedException();
        public List<TimeLog> GetTimeLogsByUserId(int userId) => throw new NotImplementedException();
    }
}
