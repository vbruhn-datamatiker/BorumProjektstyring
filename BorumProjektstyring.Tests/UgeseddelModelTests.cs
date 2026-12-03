using BorumProjektstyring.Pages;
using ClassLib.Interface;
using ClassLib.Model;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using System.Security.Claims;
using Xunit;

namespace BorumProjektstyring.Tests;

public sealed class UgeseddelModelTests
{
    [Fact]
    public void OnGet_SetsTheRequestedIsoWeek()
    {
        var timeLogs = new FakeTimeLogRepo();
        var tasks = new FakeTaskRepo();
        var model = CreateModel(timeLogs, tasks);

        var result = model.OnGet(2025, 1);

        Assert.IsType<PageResult>(result);
        Assert.Equal(2025, model.Year);
        Assert.Equal(1, model.Week);
        Assert.Equal(new DateTime(2024, 12, 30), model.WeekStart);
        Assert.Equal(new DateTime(2025, 1, 5), model.WeekEnd);
        Assert.Equal(7, model.WeekDates.Count);
    }

    [Fact]
    public void OnGet_GroupsAvailableTasksByProject()
    {
        var timeLogs = new FakeTimeLogRepo();
        var tasks = new FakeTaskRepo(
            AvailableTask(10, 100, "Project A", new DateTime(2025, 1, 1)),
            AvailableTask(11, 100, "Project A", new DateTime(2025, 1, 1)),
            AvailableTask(12, 200, "Project B", new DateTime(2025, 1, 1)));
        var model = CreateModel(timeLogs, tasks);

        model.OnGet(2025, 1);

        Assert.Equal(2, model.ProjectResults.Count);
        Assert.Equal(2, model.ProjectResults.Single(project => project.ProjectId == 100).TaskCount);
        Assert.Equal(1, model.ProjectResults.Single(project => project.ProjectId == 200).TaskCount);
    }

    [Fact]
    public void OnGet_WithSelectedProject_ShowsOnlyThatProjectsTasks()
    {
        var timeLogs = new FakeTimeLogRepo();
        var tasks = new FakeTaskRepo(
            AvailableTask(10, 100, "Project A", new DateTime(2025, 1, 1)),
            AvailableTask(11, 200, "Project B", new DateTime(2025, 1, 1)));
        var model = CreateModel(timeLogs, tasks);
        model.SelectedProjectId = 100;

        model.OnGet(2025, 1);

        var task = Assert.Single(model.ProjectTasks);
        Assert.Equal(10, task.TaskId);
        Assert.Equal("Project A", model.SelectedProjectTitle);
    }

    [Fact]
    public void OnPostSave_WithValidEntry_UpsertsTheEntry()
    {
        var timeLogs = new FakeTimeLogRepo();
        var task = AvailableTask(10, new DateTime(2025, 1, 1));
        var tasks = new FakeTaskRepo(task);
        var model = CreateModel(timeLogs, tasks);
        model.Entries =
        [
            new UgeseddelModel.TimeEntryInput
            {
                TaskId = task.TaskId,
                Date = new DateTime(2025, 1, 2),
                Type = UgeseddelModel.RegularType,
                Hours = 7.5m
            }
        ];

        var result = model.OnPostSave(2025, 1);

        Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("Uge 1 2025 er gemt.", model.SuccessMessage);
        var upsert = Assert.Single(timeLogs.Upserts);
        Assert.Equal(42, upsert.UserId);
        Assert.Equal(task.TaskId, upsert.TaskId);
        Assert.Equal(new DateTime(2025, 1, 2), upsert.Date);
        Assert.Equal(UgeseddelModel.RegularType, upsert.Type);
        Assert.Equal(7.5m, upsert.Hours);
    }

    [Fact]
    public void OnPostSave_WithHoursAboveMaximum_DoesNotSave()
    {
        var timeLogs = new FakeTimeLogRepo();
        var tasks = new FakeTaskRepo(AvailableTask(10, new DateTime(2025, 1, 1)));
        var model = CreateModel(timeLogs, tasks);
        model.Entries =
        [
            new UgeseddelModel.TimeEntryInput
            {
                TaskId = 10,
                Date = new DateTime(2025, 1, 2),
                Type = UgeseddelModel.RegularType,
                Hours = 24.01m
            }
        ];

        var result = model.OnPostSave(2025, 1);

        Assert.IsType<PageResult>(result);
        Assert.Empty(timeLogs.Upserts);
        Assert.False(model.ModelState.IsValid);
    }

    [Fact]
    public void OnPostSave_WithInvalidEntry_PreservesSubmittedHoursForDisplay()
    {
        var timeLogs = new FakeTimeLogRepo();
        var tasks = new FakeTaskRepo(AvailableTask(10, new DateTime(2025, 1, 1)));
        var model = CreateModel(timeLogs, tasks);
        model.Entries = [Entry(10, new DateTime(2025, 1, 2), UgeseddelModel.RegularType, 24.01m)];

        var result = model.OnPostSave(2025, 1);

        Assert.IsType<PageResult>(result);
        var taskDay = Assert.Single(model.Tasks).Days.Single(day => day.Date == new DateTime(2025, 1, 2));
        Assert.Equal(24.01m, taskDay.RegularHours);
    }

    [Fact]
    public void OnPostSave_WithDuplicateEntry_DoesNotSaveEitherEntry()
    {
        var timeLogs = new FakeTimeLogRepo();
        var tasks = new FakeTaskRepo(AvailableTask(10, new DateTime(2025, 1, 1)));
        var model = CreateModel(timeLogs, tasks);
        model.Entries =
        [
            Entry(10, new DateTime(2025, 1, 2), UgeseddelModel.RegularType, 4),
            Entry(10, new DateTime(2025, 1, 2), UgeseddelModel.RegularType, 5)
        ];

        var result = model.OnPostSave(2025, 1);

        Assert.IsType<PageResult>(result);
        Assert.Empty(timeLogs.Upserts);
        Assert.Contains(model.ModelState.Values.SelectMany(value => value.Errors), error =>
            error.ErrorMessage == "Ugesedlen indeholder en gentaget tidsregistrering.");
    }

    [Fact]
    public void OnPostSave_WithUnavailableTask_DoesNotSave()
    {
        var timeLogs = new FakeTimeLogRepo();
        var tasks = new FakeTaskRepo(AvailableTask(10, new DateTime(2025, 2, 1)));
        var model = CreateModel(timeLogs, tasks);
        model.Entries = [Entry(10, new DateTime(2025, 1, 2), UgeseddelModel.RegularType, 4)];

        var result = model.OnPostSave(2025, 1);

        Assert.IsType<PageResult>(result);
        Assert.Empty(timeLogs.Upserts);
        Assert.False(model.ModelState.IsValid);
    }

    [Fact]
    public void OnPostAddTask_CreatesBothEntryTypesForEachDay()
    {
        var timeLogs = new FakeTimeLogRepo();
        var task = AvailableTask(10, new DateTime(2025, 1, 1));
        var model = CreateModel(timeLogs, new FakeTaskRepo(task));

        var result = model.OnPostAddTask(task.TaskId, 2025, 1);

        Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal(14, timeLogs.Upserts.Count);
        Assert.Equal(7, timeLogs.Upserts.Count(entry => entry.Type == UgeseddelModel.RegularType));
        Assert.Equal(7, timeLogs.Upserts.Count(entry => entry.Type == UgeseddelModel.ExtraType));
        Assert.All(timeLogs.Upserts, entry => Assert.Equal(0m, entry.Hours));
    }

    private static UgeseddelModel CreateModel(FakeTimeLogRepo timeLogs, FakeTaskRepo tasks)
    {
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "42")],
                "TestAuthentication"))
        };

        var model = new UgeseddelModel(timeLogs, tasks)
        {
            PageContext = new PageContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, new TestTempDataProvider())
        };

        return model;
    }

    private sealed class TestTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
        }
    }

    private static UgeseddelModel.TimeEntryInput Entry(int taskId, DateTime date, string type, decimal hours) =>
        new() { TaskId = taskId, Date = date, Type = type, Hours = hours };

    private static VwTaskWithInfo AvailableTask(int taskId, DateTime startDate) =>
        AvailableTask(taskId, 100, "Test project", startDate);

    private static VwTaskWithInfo AvailableTask(int taskId, int projectId, string projectTitle, DateTime startDate) => new()
    {
        TaskId = taskId,
        ProjectId = projectId,
        ProjectTitle = projectTitle,
        TaskType = "Test task",
        LocationAddress = "Test address",
        TaskStartDate = startDate,
        TaskEndDate = null
    };


    // Fake repository implementations for testing. 
    private sealed class FakeTimeLogRepo : ITimeLogRepo
    {
        public List<TimeLog> Logs { get; } = [];
        public List<UpsertCall> Upserts { get; } = [];

        public List<TimeLog> GetAll() => Logs;
        public TimeLog GetById(int id) => Logs.First(log => log.LogId == id);
        public TimeLog Add(TimeLog entity) { Logs.Add(entity); return entity; }
        public TimeLog Update(TimeLog entity, int id) => entity;
        public TimeLog Delete(int id) => Logs.First(log => log.LogId == id);
        public TimeLog? GetByUserId(int userId) => Logs.FirstOrDefault(log => log.UserId == userId);
        public List<TimeLog> GetForUserAndDateRange(int userId, DateTime from, DateTime toExclusive) =>
            Logs.Where(log => log.UserId == userId && log.Date >= from && log.Date < toExclusive).ToList();
        public TimeLog? GetForUserTaskDateAndType(int userId, int taskId, DateTime date, string type) =>
            Logs.FirstOrDefault(log => log.UserId == userId && log.TaskId == taskId && log.Date.Date == date.Date && log.Type == type);

        public TimeLog Upsert(int userId, int taskId, DateTime date, string type, decimal hours)
        {
            Upserts.Add(new UpsertCall(userId, taskId, date, type, hours));
            return new TimeLog { UserId = userId, TaskId = taskId, Date = date, Type = type, Hours = hours };
        }
    }

    private sealed record UpsertCall(int UserId, int TaskId, DateTime Date, string Type, decimal Hours);

    private sealed class FakeTaskRepo : ITaskWithInfoRepo
    {
        private readonly List<VwTaskWithInfo> _tasks;

        public FakeTaskRepo(params VwTaskWithInfo[] tasks) => _tasks = [.. tasks];

        public VwTaskWithInfo? GetByTaskId(int taskId) => _tasks.FirstOrDefault(task => task.TaskId == taskId);

        public List<VwTaskWithInfo> SearchAvailableForWeek(string? search, DateTime weekStart, DateTime weekEnd) =>
            _tasks.Where(task => task.TaskStartDate.Date <= weekEnd.Date &&
                (task.TaskEndDate is null || task.TaskEndDate.Value.Date >= weekStart.Date)).ToList();
    }
}
