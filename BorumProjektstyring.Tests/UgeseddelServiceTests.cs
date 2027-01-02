using ClassLib.Interface;
using ClassLib.Model;
using ClassLib.Security;
using ClassLib.Service;
using Xunit;

namespace BorumProjektstyring.Tests;

public sealed class UgeseddelServiceTests
{
    private static readonly DateTime WeekStart = new(2026, 12, 21);
    private static readonly DateTime WeekEnd = WeekStart.AddDays(6);

    [Fact]
    public void TryAddTaskToWeek_RejectsInvalidTaskWithoutSavingEntries()
    {
        var timeLogRepo = new FakeTimeLogRepo();
        var service = CreateService(timeLogRepo: timeLogRepo);
        var week = service.ValidateWeek(2026, 52);

        var added = service.TryAddTaskToWeek(42, 0, week, out var errorMessage);

        Assert.False(added);
        Assert.Equal("Vælg en opgave før du tilføjer.", errorMessage);
        Assert.Empty(timeLogRepo.Upserts);
    }

    [Fact]
    public void TryAddTaskToWeek_UpsertsZeroRegularAndExtraHoursForAllSevenDays()
    {
        var timeLogRepo = new FakeTimeLogRepo();
        var task = CreateTask(10, 1, "Projekt A", WeekStart, WeekEnd);
        var service = CreateService(tasks: [task], timeLogRepo: timeLogRepo);
        var week = service.ValidateWeek(2026, 52);

        var added = service.TryAddTaskToWeek(42, 10, week, out var errorMessage);

        Assert.True(added);
        Assert.Null(errorMessage);
        Assert.Equal(14, timeLogRepo.Upserts.Count);
        Assert.Equal(7, timeLogRepo.Upserts.Count(u => u.Type == TimeLog.RegularType && u.Hours == 0m));
        Assert.Equal(7, timeLogRepo.Upserts.Count(u => u.Type == TimeLog.ExtraType && u.Hours == 0m));
        Assert.All(timeLogRepo.Upserts, u =>
        {
            Assert.Equal(42, u.UserId);
            Assert.Equal(10, u.TaskId);
        });
    }

    [Fact]
    public void TryAddTaskToWeek_DoesNotOverwriteExistingEntriesForTaskInSameWeek()
    {
        var timeLogRepo = new FakeTimeLogRepo(savedLogs:
        [
            new TimeLog { UserId = 42, TaskId = 10, Date = WeekStart, Type = TimeLog.RegularType, Hours = 7.5m },
            new TimeLog { UserId = 42, TaskId = 10, Date = WeekStart, Type = TimeLog.ExtraType, Hours = 1.5m }
        ]);
        var task = CreateTask(10, 1, "Projekt A", WeekStart, WeekEnd);
        var service = CreateService(tasks: [task], timeLogRepo: timeLogRepo);
        var week = service.ValidateWeek(2026, 52);

        var added = service.TryAddTaskToWeek(42, 10, week, out var errorMessage);

        Assert.True(added);
        Assert.Null(errorMessage);
        Assert.Equal(12, timeLogRepo.Upserts.Count);
        Assert.DoesNotContain(timeLogRepo.Upserts, u => u.Date == WeekStart && u.Type == TimeLog.RegularType);
        Assert.DoesNotContain(timeLogRepo.Upserts, u => u.Date == WeekStart && u.Type == TimeLog.ExtraType);
    }

    [Fact]
    public void SaveValidatedSubmission_ThrowsWhenValidationResultHasErrors()
    {
        var service = CreateService();
        var invalidResult = new UgeseddelValidationResult
        {
            Errors = [new UgeseddelValidationError(string.Empty, "Fejl")]
        };

        Assert.Throws<InvalidOperationException>(() => service.SaveValidatedSubmission(42, invalidResult));
    }

    [Fact]
    public void SaveValidatedSubmission_PersistsEntriesAbsencesAndNotes()
    {
        var timeLogRepo = new FakeTimeLogRepo();
        var absenceRepo = new FakeAbsenceRepo();
        var noteRepo = new FakeNoteRepo();
        var service = CreateService(timeLogRepo: timeLogRepo, absenceRepo: absenceRepo, noteRepo: noteRepo);

        var validationResult = new UgeseddelValidationResult
        {
            ValidEntries =
            [
                new TimeEntrySubmission(10, WeekStart, TimeLog.RegularType, 7.5m),
                new TimeEntrySubmission(10, WeekStart, TimeLog.ExtraType, 1.5m)
            ],
            ValidAbsences =
            [
                new AbsenceSubmission(WeekStart.AddDays(1), AbsenceTypes.Sickness, "Syg"),
                new AbsenceSubmission(WeekStart.AddDays(2), "", null)
            ],
            PreparedTaskNotes =
            [
                new PreparedTaskNote(10, WeekStart, 1.5m, "  Ekstra arbejde  "),
                new PreparedTaskNote(10, WeekStart.AddDays(1), 0m, null)
            ]
        };

        service.SaveValidatedSubmission(42, validationResult);

        Assert.Equal(2, timeLogRepo.Upserts.Count);
        Assert.Single(absenceRepo.Upserts);
        Assert.Equal((42, WeekStart.AddDays(1), AbsenceTypes.Sickness, "Syg"), absenceRepo.Upserts[0]);
        Assert.Single(absenceRepo.DeletedDates);
        Assert.Equal((42, WeekStart.AddDays(2)), absenceRepo.DeletedDates[0]);
        Assert.Single(noteRepo.Upserts);
        Assert.Equal((42, 10, WeekStart, "Ekstra arbejde"), noteRepo.Upserts[0]);
        Assert.Single(noteRepo.Deletes);
        Assert.Equal((42, 10, WeekStart.AddDays(1)), noteRepo.Deletes[0]);
    }

    [Fact]
    public void LoadWeek_LoadsSavedHoursNotesAbsencesAndFiltersAvailableProjects()
    {
        var task1 = CreateTask(10, 1, "Projekt A", WeekStart, WeekEnd, "Tømrer", "Hovedgaden 1");
        var task2 = CreateTask(11, 1, "Projekt A", WeekStart.AddDays(1), WeekEnd, "Maler", "Hovedgaden 2");
        var unavailableTask = CreateTask(12, 2, "Projekt B", WeekEnd.AddDays(2), null, "El", "Sidevej 3");

        var projectA = new Project { ProjectId = 1, ProjectTitle = "Projekt A", Customer = new Customer { Name = "Kunde A" } };
        var projectB = new Project { ProjectId = 2, ProjectTitle = "Projekt B", Customer = new Customer { Name = "Kunde B" } };

        var timeLogRepo = new FakeTimeLogRepo(viewRows:
        [
            new VwTimeLogWithTaskAndNote
            {
                UserId = 42,
                TaskId = 10,
                Date = WeekStart,
                TimeLogType = TimeLog.RegularType,
                Hours = 7.5m
            },
            new VwTimeLogWithTaskAndNote
            {
                UserId = 42,
                TaskId = 10,
                Date = WeekStart,
                TimeLogType = TimeLog.ExtraType,
                Hours = 1.5m,
                NoteDescription = "Overarbejde mandag"
            }
        ]);

        var absenceRepo = new FakeAbsenceRepo(savedAbsences:
        [
            new Absence
            {
                UserId = 42,
                Date = WeekStart.AddDays(2),
                Discriminator = AbsenceTypes.Vacation,
                Description = "Fridag"
            }
        ]);

        var service = CreateService(
            tasks: [task1, task2, unavailableTask],
            availableTasksForWeek: [task1, task2],
            projects: [projectA, projectB],
            timeLogRepo: timeLogRepo,
            absenceRepo: absenceRepo);

        var week = service.ValidateWeek(2026, 52);
        var data = service.LoadWeek(42, week, projectSearch: null, selectedProjectId: 1);

        Assert.Single(data.Tasks);
        Assert.Equal(10, data.Tasks[0].TaskId);
        Assert.Equal(9.0m, data.Tasks[0].WeeklyTotal);
        Assert.Equal(7, data.Tasks[0].Days.Count);
        Assert.Equal(7.5m, data.Tasks[0].Days[0].RegularHours);
        Assert.Equal(1.5m, data.Tasks[0].Days[0].ExtraHours);
        Assert.Equal(7, data.TaskNotes.Count);
        Assert.Equal("Overarbejde mandag", data.TaskNotes[0].Description);
        Assert.Equal(7, data.Absences.Count);
        Assert.Equal(AbsenceTypes.Vacation, data.Absences[2].Type);
        Assert.Single(data.FilteredProjects);
        Assert.Equal(1, data.SelectedProjectId);
        Assert.Equal("Projekt A", data.SelectedProjectTitle);
        Assert.Equal([11, 10], data.ProjectTasks.Select(t => t.TaskId).ToArray());
    }

    [Fact]
    public void LoadWeek_PreservesSubmittedInputsAndClearsUnavailableSelectedProject()
    {
        var task = CreateTask(10, 1, "Projekt A", WeekStart, WeekEnd);
        var projectA = new Project { ProjectId = 1, ProjectTitle = "Projekt A", Customer = new Customer { Name = "Kunde A" } };
        var timeLogRepo = new FakeTimeLogRepo(viewRows:
        [
            new VwTimeLogWithTaskAndNote
            {
                UserId = 42,
                TaskId = 10,
                Date = WeekStart,
                TimeLogType = TimeLog.RegularType,
                Hours = 4m
            }
        ]);

        var service = CreateService(
            tasks: [task],
            availableTasksForWeek: [task],
            projects: [projectA],
            timeLogRepo: timeLogRepo);

        var week = service.ValidateWeek(2026, 52);
        var data = service.LoadWeek(
            42,
            week,
            projectSearch: null,
            selectedProjectId: 999,
            submittedEntries: [new TimeEntrySubmission(10, WeekStart, TimeLog.RegularType, 6m)],
            submittedAbsences: [new AbsenceSubmission(WeekStart.AddDays(1), AbsenceTypes.Sickness, "Sygdom")],
            submittedTaskNotes: [new TaskNoteSubmission(10, WeekStart, "Ny tekst")]);

        Assert.Equal(6m, data.Tasks[0].Days[0].RegularHours);
        Assert.Equal("Ny tekst", data.TaskNotes[0].Description);
        Assert.Equal(AbsenceTypes.Sickness, data.Absences[1].Type);
        Assert.Null(data.SelectedProjectId);
        Assert.Empty(data.ProjectTasks);
        Assert.Null(data.SelectedProjectTitle);
    }

    private static UgeseddelService CreateService(
        IEnumerable<VwTaskWithInfo>? tasks = null,
        IEnumerable<VwTaskWithInfo>? availableTasksForWeek = null,
        IEnumerable<Project>? projects = null,
        FakeTimeLogRepo? timeLogRepo = null,
        FakeAbsenceRepo? absenceRepo = null,
        FakeNoteRepo? noteRepo = null)
    {
        var resolvedTaskRepo = new FakeTaskWithInfoRepo(tasks ?? [], availableTasksForWeek);
        var resolvedTimeLogRepo = timeLogRepo ?? new FakeTimeLogRepo();
        var resolvedAbsenceRepo = absenceRepo ?? new FakeAbsenceRepo();
        var resolvedNoteRepo = noteRepo ?? new FakeNoteRepo();
        var resolvedProjectRepo = new FakeProjectRepo(projects ?? []);
        var resolvedUserRepo = new FakeUserRepo();
        var filter = new TimeLogFilter(resolvedProjectRepo, resolvedTimeLogRepo, resolvedUserRepo);
        var validator = new UgeseddelValidator(resolvedTaskRepo, resolvedTimeLogRepo);

        return new UgeseddelService(
            resolvedTimeLogRepo,
            resolvedTaskRepo,
            resolvedAbsenceRepo,
            resolvedNoteRepo,
            filter,
            validator);
    }

    private static VwTaskWithInfo CreateTask(
        int taskId,
        int projectId,
        string projectTitle,
        DateTime startDate,
        DateTime? endDate,
        string taskType = "Maler",
        string address = "Byvej 1") => new()
        {
            TaskId = taskId,
            ProjectId = projectId,
            ProjectTitle = projectTitle,
            TaskStartDate = startDate,
            TaskEndDate = endDate,
            TaskType = taskType,
            LocationAddress = address
        };

    private sealed class FakeTaskWithInfoRepo(
        IEnumerable<VwTaskWithInfo> tasks,
        IEnumerable<VwTaskWithInfo>? availableTasksForWeek = null) : ITaskWithInfoRepo
    {
        private readonly Dictionary<int, VwTaskWithInfo> _tasks = tasks.ToDictionary(t => t.TaskId);
        private readonly List<VwTaskWithInfo> _available = (availableTasksForWeek ?? tasks).ToList();

        public VwTaskWithInfo? GetByTaskId(int taskId) =>
            _tasks.TryGetValue(taskId, out var task) ? task : null;

        public List<VwTaskWithInfo> SearchAvailableForWeek(string? search, DateTime weekStart, DateTime weekEnd) =>
            _available.ToList();
    }

    private sealed class FakeTimeLogRepo(
        IEnumerable<VwTimeLogWithTaskAndNote>? viewRows = null,
        IEnumerable<TimeLog>? savedLogs = null) : ITimeLogRepo
    {
        private readonly List<VwTimeLogWithTaskAndNote> _viewRows = (viewRows ?? []).ToList();
        private readonly List<TimeLog> _savedLogs = (savedLogs ?? []).ToList();

        public List<(int UserId, int TaskId, DateTime Date, string Type, decimal Hours)> Upserts { get; } = [];

        public List<VwTimeLogWithTaskAndNote> GetViewForUserAndDateRange(int userId, DateTime from, DateTime toExclusive) =>
            _viewRows.Where(r => r.UserId == userId && r.Date >= from && r.Date < toExclusive).ToList();

        public TimeLog Upsert(int userId, int taskId, DateTime date, string type, decimal hours)
        {
            Upserts.Add((userId, taskId, date.Date, type, hours));
            return new TimeLog { UserId = userId, TaskId = taskId, Date = date.Date, Type = type, Hours = hours };
        }

        public List<TimeLog> GetForUserAndDateRange(int userId, DateTime from, DateTime toExclusive) =>
            _savedLogs.Where(l => l.UserId == userId && l.Date >= from && l.Date < toExclusive).ToList();
        public TimeLog Add(TimeLog entity) => throw new NotImplementedException();
        public TimeLog Delete(int id) => throw new NotImplementedException();
        public List<TimeLog> GetAll() => throw new NotImplementedException();
        public TimeLog GetById(int id) => throw new NotImplementedException();
        public TimeLog Update(TimeLog entity, int id) => throw new NotImplementedException();
        public TimeLog? GetByUserId(int userId) => throw new NotImplementedException();
        public TimeLog? GetForUserTaskDateAndType(int userId, int taskId, DateTime date, string type) => throw new NotImplementedException();
        public List<TimeLog> GetTimeLogsByProjectId(int projectId) => throw new NotImplementedException();
        public ClassLib.Model.Task GetTaskByTimeLogId(int timeLogId) => throw new NotImplementedException();
        public List<TimeLog> GetTimeLogsByUserId(int userId) => throw new NotImplementedException();
    }

    private sealed class FakeAbsenceRepo(IEnumerable<Absence>? savedAbsences = null) : IAbsenceRepo
    {
        private readonly List<Absence> _savedAbsences = (savedAbsences ?? []).ToList();

        public List<(int UserId, DateTime Date, string Type, string? Description)> Upserts { get; } = [];
        public List<(int UserId, DateTime Date)> DeletedDates { get; } = [];

        public List<Absence> GetForUserAndDateRange(int userId, DateTime from, DateTime toExclusive) =>
            _savedAbsences.Where(a => a.UserId == userId && a.Date >= from && a.Date < toExclusive).ToList();

        public Absence Upsert(int userId, DateTime date, string type, string? description)
        {
            Upserts.Add((userId, date.Date, type, description));
            return new Absence { UserId = userId, Date = date.Date, Discriminator = type, Description = description };
        }

        public void DeleteForUserAndDate(int userId, DateTime date)
        {
            DeletedDates.Add((userId, date.Date));
        }

        public Absence? GetForUserAndDate(int userId, DateTime date) => throw new NotImplementedException();
        public List<Absence> GetAbsencesByProjectId(int projectId) => throw new NotImplementedException();
        public List<Absence> GetAll() => throw new NotImplementedException();
        public Absence GetById(int id) => throw new NotImplementedException();
        public Absence Add(Absence entity) => throw new NotImplementedException();
        public Absence Update(Absence entity, int id) => throw new NotImplementedException();
        public Absence Delete(int id) => throw new NotImplementedException();
    }

    private sealed class FakeNoteRepo : INoteRepo
    {
        public List<(int UserId, int TaskId, DateTime Date, string Description)> Upserts { get; } = [];
        public List<(int UserId, int TaskId, DateTime Date)> Deletes { get; } = [];

        public Note UpsertTaskDayExtraWorkNote(int userId, int taskId, DateTime date, string description)
        {
            Upserts.Add((userId, taskId, date.Date, description));
            return new Note { OwnerUserId = userId, TaskId = taskId, Description = description };
        }

        public void DeleteTaskDayExtraWorkNote(int userId, int taskId, DateTime date)
        {
            Deletes.Add((userId, taskId, date.Date));
        }

        public List<Note> GetNotesByProjectId(int projectId) => throw new NotImplementedException();
        public List<Note> GetNotesByTaskId(int taskId) => throw new NotImplementedException();
        public Note? GetTaskDayExtraWorkNote(int userId, int taskId, DateTime date) => throw new NotImplementedException();
        public List<Note> GetAll() => throw new NotImplementedException();
        public Note GetById(int id) => throw new NotImplementedException();
        public Note Add(Note entity) => throw new NotImplementedException();
        public Note Update(Note entity, int id) => throw new NotImplementedException();
        public Note Delete(int id) => throw new NotImplementedException();
    }

    private sealed class FakeProjectRepo(IEnumerable<Project> projects) : IProjectRepo
    {
        private readonly List<Project> _projects = projects.ToList();

        public List<Project> GetAll() => _projects.ToList();
        public Project GetById(int id) => throw new NotImplementedException();
        public Project Add(Project entity) => throw new NotImplementedException();
        public Project Update(Project entity, int id) => throw new NotImplementedException();
        public Project Delete(int id) => throw new NotImplementedException();
        public List<Project> GetProjectsByCustomerId(int customerId) => throw new NotImplementedException();
        public Project? AddUserToProject(int projectId, int userId) => throw new NotImplementedException();
    }

    private sealed class FakeUserRepo : IUserRepo
    {
        public List<User> GetAll() => [];
        public User GetById(int id) => throw new NotImplementedException();
        public User Add(User entity) => throw new NotImplementedException();
        public User Update(User entity, int id) => throw new NotImplementedException();
        public User Delete(int id) => throw new NotImplementedException();
        public User? UpdateImagePath(int id, string? imagePath) => throw new NotImplementedException();
        public List<User> GetAllWithAuth() => throw new NotImplementedException();
        public User? SoftDelete(int id) => throw new NotImplementedException();
        public User? Restore(int id) => throw new NotImplementedException();
        public List<User> GetInactiveWithAuth() => throw new NotImplementedException();
    }
}
