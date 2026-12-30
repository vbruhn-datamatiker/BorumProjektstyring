using ClassLib.Interface;
using ClassLib.Model;
using ClassLib.Security;
using System.Security.Claims;

namespace ClassLib.Service;

public sealed class UgeseddelService
{
    private readonly ITimeLogRepo _timeLogRepo;
    private readonly ITaskWithInfoRepo _taskRepo;
    private readonly IAbsenceRepo _absenceRepo;
    private readonly INoteRepo _noteRepo;
    private readonly TimeLogFilter _timeLogFilter;
    private readonly UgeseddelValidator _validator;

    public UgeseddelService(
        ITimeLogRepo timeLogRepo,
        ITaskWithInfoRepo taskRepo,
        IAbsenceRepo absenceRepo,
        INoteRepo noteRepo,
        TimeLogFilter timeLogFilter,
        UgeseddelValidator validator)
    {
        _timeLogRepo = timeLogRepo;
        _taskRepo = taskRepo;
        _absenceRepo = absenceRepo;
        _noteRepo = noteRepo;
        _timeLogFilter = timeLogFilter;
        _validator = validator;
    }

    public int GetCurrentUserId(ClaimsPrincipal user)
    {
        return _validator.GetCurrentUserId(user);
    }

    public ValidatedWeek ValidateWeek(int? year, int? week, DateTime? referenceDate = null)
    {
        return _validator.ValidateWeek(year, week, referenceDate);
    }

    public bool TryAddTaskToWeek(int userId, int? taskId, ValidatedWeek week, out string? errorMessage)
    {
        ArgumentNullException.ThrowIfNull(week);

        if (!_validator.TryValidateTaskForWeek(taskId, week.WeekStart, week.WeekEnd, out var selectedTaskId, out errorMessage))
        {
            return false;
        }

        // Using existingKeys to track which task/date/type combinations already exist in the database for the user and week.
        // This prevents overwriting existing logged hours when adding a new task to the week.
        // Used when clicking the button in OpgaveDetaljer to add a task to the week, ensuring that existing hours from that task are not overwritten by zero-hour entries.
        var existingKeys = _timeLogRepo
            .GetForUserAndDateRange(userId, week.WeekStart, week.WeekEnd.AddDays(1))
            .Where(log => log.TaskId == selectedTaskId)
            .Select(log => CreateHoursKey(log.TaskId, log.Date.Date, log.Type))
            .ToHashSet();

        // Add zero-hour entries only for missing days/types so existing logged hours are not overwritten.
        foreach (var date in week.WeekDates)
        {
            if (!existingKeys.Contains(CreateHoursKey(selectedTaskId, date.Date, TimeLog.RegularType)))
            {
                _timeLogRepo.Upsert(userId, selectedTaskId, date, TimeLog.RegularType, 0m);
            }

            if (!existingKeys.Contains(CreateHoursKey(selectedTaskId, date.Date, TimeLog.ExtraType)))
            {
                _timeLogRepo.Upsert(userId, selectedTaskId, date, TimeLog.ExtraType, 0m);
            }
        }

        return true;
    }

    public UgeseddelValidationResult ValidateSubmission(
        int userId,
        DateTime weekStart,
        DateTime weekEnd,
        IList<TimeEntrySubmission> entries,
        IList<TaskNoteSubmission> taskNotes,
        IList<AbsenceSubmission> absences)
    {
        return _validator.ValidateSubmission(
            userId,
            weekStart,
            weekEnd,
            entries,
            taskNotes,
            absences);
    }

    public void SaveValidatedSubmission(int userId, UgeseddelValidationResult validationResult)
    {
        ArgumentNullException.ThrowIfNull(validationResult);

        if (!validationResult.IsValid)
        {
            throw new InvalidOperationException("Kan ikke gemme en ugeseddel med valideringsfejl.");
        }

        SaveEntries(userId, validationResult.ValidEntries);
        SaveAbsences(userId, validationResult.ValidAbsences);
        SaveTaskNotes(userId, validationResult.PreparedTaskNotes);
    }

    public UgeseddelWeekData LoadWeek(
        int userId,
        ValidatedWeek week,
        string? projectSearch = null,
        int? selectedProjectId = null,
        IReadOnlyList<TimeEntrySubmission>? submittedEntries = null,
        IReadOnlyList<AbsenceSubmission>? submittedAbsences = null,
        IReadOnlyList<TaskNoteSubmission>? submittedTaskNotes = null)
    {
        ArgumentNullException.ThrowIfNull(week);

        var preservedEntries = submittedEntries ?? [];
        var preservedAbsences = submittedAbsences ?? [];
        var preservedTaskNotes = submittedTaskNotes ?? [];

        var viewRows = _timeLogRepo.GetViewForUserAndDateRange(userId, week.WeekStart, week.WeekEnd.AddDays(1));
        var savedAbsences = _absenceRepo.GetForUserAndDateRange(userId, week.WeekStart, week.WeekEnd.AddDays(1));

        // Build lookup dictionaries for saved hours and extra-work notes for quick access while constructing week rows.
        var hoursByTaskDateAndType = viewRows
            .GroupBy(row => CreateHoursKey(row.TaskId, row.Date.Date, row.TimeLogType))
            .ToDictionary(
                group => group.Key,
                group => group.Select(item => item.Hours).FirstOrDefault());

        var noteDescriptionByTaskAndDate = viewRows
            .Where(row =>
                row.TimeLogType == TimeLog.ExtraType &&
                !string.IsNullOrWhiteSpace(row.NoteDescription))
            .GroupBy(row => CreateTaskDayKey(row.TaskId, row.Date.Date))
            .ToDictionary(
                group => group.Key,
                group => group.Select(item => item.NoteDescription).FirstOrDefault());

        // Include all unique task IDs from both saved view rows and submitted entries.
        var taskIds = viewRows.Select(row => row.TaskId)
            .Concat(preservedEntries.Select(entry => entry.TaskId))
            .Distinct()
            .ToList();

        var rows = new List<TaskWeekRow>();
        var taskNotes = new List<PreparedTaskNote>();

        foreach (var taskId in taskIds)
        {
            var task = _taskRepo.GetByTaskId(taskId);
            if (task is null || !_validator.IsTaskAvailableForWeek(task, week.WeekStart, week.WeekEnd))
            {
                continue;
            }

            var row = new TaskWeekRow
            {
                TaskId = task.TaskId,
                ProjectTitle = task.ProjectTitle,
                TaskDescription = task.TaskType,
                LocationAddress = task.LocationAddress
            };

            foreach (var date in week.WeekDates)
            {
                var day = date.Date;
                var regular = preservedEntries.FirstOrDefault(entry =>
                    entry.TaskId == taskId && entry.Date.Date == day && entry.Type == TimeLog.RegularType)?.Hours
                    ?? (hoursByTaskDateAndType.TryGetValue(CreateHoursKey(taskId, day, TimeLog.RegularType), out var regularHours)
                        ? regularHours
                        : 0m);
                var extra = preservedEntries.FirstOrDefault(entry =>
                    entry.TaskId == taskId && entry.Date.Date == day && entry.Type == TimeLog.ExtraType)?.Hours
                    ?? (hoursByTaskDateAndType.TryGetValue(CreateHoursKey(taskId, day, TimeLog.ExtraType), out var extraHours)
                        ? extraHours
                        : 0m);

                row.Days.Add(new TaskDayRow { Date = date, RegularHours = regular, ExtraHours = extra });

                var submittedNote = preservedTaskNotes.FirstOrDefault(note =>
                    note.TaskId == taskId && note.Date.Date == day);
                var noteDescription = submittedNote is not null
                    ? submittedNote.Description
                    : (noteDescriptionByTaskAndDate.TryGetValue(CreateTaskDayKey(taskId, day), out var savedDescription)
                        ? savedDescription
                        : null);

                taskNotes.Add(new PreparedTaskNote(taskId, date, extra, noteDescription));
            }

            rows.Add(row);
        }

        var absences = week.WeekDates
            .Select(date =>
            {
                var submittedAbsence = preservedAbsences.FirstOrDefault(absence => absence.Date.Date == date.Date);
                if (submittedAbsence is not null)
                {
                    return new AbsenceSubmission(date, submittedAbsence.Type, submittedAbsence.Description);
                }

                var savedAbsence = savedAbsences.FirstOrDefault(absence => absence.Date.Date == date.Date);
                return new AbsenceSubmission(date, savedAbsence?.Discriminator, savedAbsence?.Description);
            })
            .ToList();

        var matchingTasks = _taskRepo.SearchAvailableForWeek(null, week.WeekStart, week.WeekEnd).ToList();
        var availableProjectIds = matchingTasks
            .Select(task => task.ProjectId)
            .ToHashSet();

        var filteredProjects = _timeLogFilter
            .GetFilteredAndSortedProjects(projectSearch)
            .Where(project => availableProjectIds.Contains(project.ProjectId))
            .ToList();

        var resolvedProjectId = selectedProjectId.HasValue &&
            filteredProjects.Any(project => project.ProjectId == selectedProjectId.Value)
                ? selectedProjectId
                : null;

        IReadOnlyList<VwTaskWithInfo> projectTasks = [];
        string? selectedProjectTitle = null;

        if (resolvedProjectId.HasValue)
        {
            var projectId = resolvedProjectId.Value;
            var matchingProjectTasks = matchingTasks
                .Where(task => task.ProjectId == projectId)
                .OrderBy(task => task.TaskType)
                .ThenBy(task => task.TaskStartDate)
                .ToList();

            projectTasks = matchingProjectTasks;
            selectedProjectTitle = filteredProjects.FirstOrDefault(project => project.ProjectId == projectId)?.ProjectTitle
                ?? matchingProjectTasks.FirstOrDefault()?.ProjectTitle;
        }

        return new UgeseddelWeekData
        {
            Tasks = rows,
            TaskNotes = taskNotes,
            Absences = absences,
            FilteredProjects = filteredProjects,
            SelectedProjectId = resolvedProjectId,
            ProjectTasks = projectTasks,
            SelectedProjectTitle = selectedProjectTitle
        };
    }

    private void SaveEntries(int userId, IEnumerable<TimeEntrySubmission> entries)
    {
        foreach (var entry in entries)
        {
            _timeLogRepo.Upsert(userId, entry.TaskId, entry.Date.Date, entry.Type, entry.Hours);
        }
    }

    private void SaveAbsences(int userId, IEnumerable<AbsenceSubmission> absences)
    {
        foreach (var absence in absences)
        {
            if (string.IsNullOrWhiteSpace(absence.Type))
            {
                _absenceRepo.DeleteForUserAndDate(userId, absence.Date.Date);
            }
            else
            {
                _absenceRepo.Upsert(userId, absence.Date.Date, absence.Type, absence.Description);
            }
        }
    }

    private void SaveTaskNotes(int userId, IEnumerable<PreparedTaskNote> taskNotes)
    {
        // Save or delete task notes based on the extra hours and description.
        // If there are extra hours and a description, save the note.
        // If not, delete the note if it exists.
        foreach (var note in taskNotes)
        {
            if (note.ExtraHours > 0)
            {
                _noteRepo.UpsertTaskDayExtraWorkNote(
                    userId,
                    note.TaskId,
                    note.Date,
                    note.Description!.Trim());
            }
            else
            {
                _noteRepo.DeleteTaskDayExtraWorkNote(userId, note.TaskId, note.Date);
            }
        }
    }

    private static (int TaskId, DateTime Date, string TimeLogType) CreateHoursKey(int taskId, DateTime date, string timeLogType)
    {
        return (taskId, date.Date, timeLogType);
    }

    private static (int TaskId, DateTime Date) CreateTaskDayKey(int taskId, DateTime date)
    {
        return (taskId, date.Date);
    }
}

