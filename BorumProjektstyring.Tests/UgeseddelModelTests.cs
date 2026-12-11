using BorumProjektstyring.Pages;
using ClassLib.Interface;
using ClassLib.Model;
using ClassLib.Service;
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

        Assert.Equal(2, model.ProjectOptions.Count);
        Assert.Contains(model.ProjectOptions, option => option.Value == "100");
        Assert.Contains(model.ProjectOptions, option => option.Value == "200");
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

    [Theory]
    [InlineData(AbsenceTypes.Sickness)]
    [InlineData(AbsenceTypes.Vacation)]
    public void OnPostSave_SavesTheSelectedAbsenceType(string absenceType)
    {
        var absences = new FakeAbsenceRepo();
        var model = CreateModel(new FakeTimeLogRepo(), new FakeTaskRepo(), absences);
        model.Absences = [AbsenceInput(new DateTime(2025, 1, 2), absenceType, "Planned")];

        var result = model.OnPostSave(2025, 1);

        Assert.IsType<RedirectToPageResult>(result);
        var saved = Assert.Single(absences.Upserts);
        Assert.Equal(42, saved.UserId);
        Assert.Equal(new DateTime(2025, 1, 2), saved.Date);
        Assert.Equal(absenceType, saved.Type);
        Assert.Equal("Planned", saved.Description);
    }

    [Fact]
    public void OnPostSave_WithEmptyAbsenceType_ClearsTheAbsence()
    {
        var absences = new FakeAbsenceRepo();
        absences.Absences.Add(new Absence
        {
            AbsenceId = 1,
            UserId = 42,
            Date = new DateTime(2025, 1, 2),
            Discriminator = AbsenceTypes.Sickness
        });
        var model = CreateModel(new FakeTimeLogRepo(), new FakeTaskRepo(), absences);
        model.Absences = [AbsenceInput(new DateTime(2025, 1, 2), null)];

        var result = model.OnPostSave(2025, 1);

        Assert.IsType<RedirectToPageResult>(result);
        Assert.Contains((42, new DateTime(2025, 1, 2)), absences.Deletes);
        Assert.Empty(absences.Absences);
    }

    [Fact]
    public void OnPostSave_WithExistingAbsence_UpdatesIt()
    {
        var absences = new FakeAbsenceRepo();
        absences.Absences.Add(new Absence
        {
            AbsenceId = 1,
            UserId = 42,
            Date = new DateTime(2025, 1, 2),
            Discriminator = AbsenceTypes.Sickness
        });
        var model = CreateModel(new FakeTimeLogRepo(), new FakeTaskRepo(), absences);
        model.Absences = [AbsenceInput(new DateTime(2025, 1, 2), AbsenceTypes.Vacation)];

        var result = model.OnPostSave(2025, 1);

        Assert.IsType<RedirectToPageResult>(result);
        var saved = Assert.Single(absences.Absences);
        Assert.Equal(AbsenceTypes.Vacation, saved.Discriminator);
        Assert.Single(absences.Upserts);
    }

    [Fact]
    public void OnPostSave_WithDuplicateAbsenceDates_DoesNotSaveEitherAbsence()
    {
        var absences = new FakeAbsenceRepo();
        var model = CreateModel(new FakeTimeLogRepo(), new FakeTaskRepo(), absences);
        model.Absences =
        [
            AbsenceInput(new DateTime(2025, 1, 2), AbsenceTypes.Sickness),
            AbsenceInput(new DateTime(2025, 1, 2), AbsenceTypes.Vacation)
        ];

        var result = model.OnPostSave(2025, 1);

        Assert.IsType<PageResult>(result);
        Assert.Empty(absences.Upserts);
        Assert.Contains(model.ModelState.Values.SelectMany(value => value.Errors), error =>
            error.ErrorMessage == "Ugesedlen indeholder et gentaget fravær.");
    }

    [Fact]
    public void OnPostSave_WithAbsenceOutsideSelectedWeek_DoesNotSave()
    {
        var absences = new FakeAbsenceRepo();
        var model = CreateModel(new FakeTimeLogRepo(), new FakeTaskRepo(), absences);
        model.Absences = [AbsenceInput(new DateTime(2025, 1, 6), AbsenceTypes.Sickness)];

        var result = model.OnPostSave(2025, 1);

        Assert.IsType<PageResult>(result);
        Assert.Empty(absences.Upserts);
        Assert.Contains(model.ModelState.Values.SelectMany(value => value.Errors), error =>
            error.ErrorMessage == "En fraværsdato ligger uden for den valgte uge.");
    }

    [Fact]
    public void OnPostSave_WithWorkHoursOnAbsentDay_DoesNotSaveEitherEntry()
    {
        var timeLogs = new FakeTimeLogRepo();
        var absences = new FakeAbsenceRepo();
        var task = AvailableTask(10, new DateTime(2025, 1, 1));
        var model = CreateModel(timeLogs, new FakeTaskRepo(task), absences);
        model.Entries = [Entry(10, new DateTime(2025, 1, 2), UgeseddelModel.RegularType, 7.5m)];
        model.Absences = [AbsenceInput(new DateTime(2025, 1, 2), AbsenceTypes.Sickness)];

        var result = model.OnPostSave(2025, 1);

        Assert.IsType<PageResult>(result);
        Assert.Empty(timeLogs.Upserts);
        Assert.Empty(absences.Upserts);
        Assert.Contains(model.ModelState.Values.SelectMany(value => value.Errors), error =>
            error.ErrorMessage == "Der kan ikke registreres fravær på en dag med arbejdstimer.");
    }

    private static UgeseddelModel CreateModel(
        FakeTimeLogRepo timeLogs,
        FakeTaskRepo tasks,
        FakeAbsenceRepo? absences = null)
    {
        absences ??= new FakeAbsenceRepo();
        var projects = tasks.GetProjects();
        var projectRepo = new FakeProjectRepo(projects);
        var users = new FakeUserRepo();
        var timeLogFilter = new TimeLogFilter(projectRepo, timeLogs, users);
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "42")],
                "TestAuthentication"))
        };

        var model = new UgeseddelModel(timeLogs, tasks, absences, timeLogFilter)
        {
            PageContext = new PageContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, new TestTempDataProvider())
        };

        return model;
    }

    private sealed class FakeAbsenceRepo : IAbsenceRepo
    {
        public List<Absence> Absences { get; } = [];
        public List<AbsenceUpsertCall> Upserts { get; } = [];
        public List<(int UserId, DateTime Date)> Deletes { get; } = [];

        public List<Absence> GetAll() => Absences;
        public Absence GetById(int id) => Absences.First(absence => absence.AbsenceId == id);
        public Absence Add(Absence entity) { Absences.Add(entity); return entity; }
        public Absence Update(Absence entity, int id) => entity;
        public Absence Delete(int id) => Absences.First(absence => absence.AbsenceId == id);

        public List<Absence> GetForUserAndDateRange(int userId, DateTime from, DateTime toExclusive) =>
            Absences.Where(absence => absence.UserId == userId &&
                absence.Date >= from && absence.Date < toExclusive).ToList();

        public Absence? GetForUserAndDate(int userId, DateTime date) =>
            Absences.FirstOrDefault(absence => absence.UserId == userId && absence.Date.Date == date.Date);

        public Absence Upsert(int userId, DateTime date, string type, string? description)
        {
            var absence = GetForUserAndDate(userId, date);
            if (absence is null)
            {
                absence = new Absence { UserId = userId, Date = date.Date };
                Absences.Add(absence);
            }

            absence.Discriminator = type;
            absence.Description = description;
            Upserts.Add(new AbsenceUpsertCall(userId, date.Date, type, description));
            return absence;
        }

        public List<Absence> GetAbsencesByProjectId(int projectId) => [];

        public void DeleteForUserAndDate(int userId, DateTime date)
        {
            Deletes.Add((userId, date.Date));
            var absence = GetForUserAndDate(userId, date);
            if (absence is not null)
                Absences.Remove(absence);
        }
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

    private static UgeseddelModel.AbsenceInput AbsenceInput(DateTime date, string? type, string? description = null) =>
        new() { Date = date, Type = type, Description = description };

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

        public List<TimeLog> GetTimeLogsByProjectId(int projectId) =>
            Logs.Where(log => log.Task?.ProjectId == projectId).ToList();

        public ClassLib.Model.Task GetTaskByTimeLogId(int timeLogId)
        {
            var log = GetById(timeLogId);
            return log.Task ?? new ClassLib.Model.Task { TaskId = log.TaskId };
        }
    }

    private sealed record UpsertCall(int UserId, int TaskId, DateTime Date, string Type, decimal Hours);
    private sealed record AbsenceUpsertCall(int UserId, DateTime Date, string Type, string? Description);

    private sealed class FakeTaskRepo : ITaskWithInfoRepo
    {
        private readonly List<VwTaskWithInfo> _tasks;

        public FakeTaskRepo(params VwTaskWithInfo[] tasks) => _tasks = [.. tasks];

        public VwTaskWithInfo? GetByTaskId(int taskId) => _tasks.FirstOrDefault(task => task.TaskId == taskId);

        public List<Project> GetProjects() => _tasks
            .GroupBy(task => new { task.ProjectId, task.ProjectTitle })
            .Select(group => new Project
            {
                ProjectId = group.Key.ProjectId,
                ProjectTitle = group.Key.ProjectTitle,
                Customer = new Customer { Name = "Test customer" }
            })
            .ToList();

        public List<VwTaskWithInfo> SearchAvailableForWeek(string? search, DateTime weekStart, DateTime weekEnd) =>
            _tasks.Where(task => task.TaskStartDate.Date <= weekEnd.Date &&
                (task.TaskEndDate is null || task.TaskEndDate.Value.Date >= weekStart.Date)).ToList();
    }

    private sealed class FakeProjectRepo : IProjectRepo
    {
        private readonly List<Project> _projects;

        public FakeProjectRepo(List<Project> projects)
        {
            _projects = projects;
        }

        public List<Project> GetAll() => _projects;
        public Project GetById(int id) => _projects.First(project => project.ProjectId == id);
        public Project Add(Project entity) { _projects.Add(entity); return entity; }
        public Project Update(Project entity, int id) => entity;
        public Project Delete(int id) => _projects.First(project => project.ProjectId == id);
        public List<Project> GetProjectsByCustomerId(int customerId) => [];
        public Project? AddUserToProject(int projectId, int userId) => _projects.FirstOrDefault(project => project.ProjectId == projectId);
    }

    private sealed class FakeUserRepo : IRepo<User>
    {
        private readonly List<User> _users = [];

        public List<User> GetAll() => _users;
        public User GetById(int id) => _users.First(user => user.UserId == id);
        public User Add(User entity) { _users.Add(entity); return entity; }
        public User Update(User entity, int id) => entity;
        public User Delete(int id) => _users.First(user => user.UserId == id);
    }
}
