using ClassLib.Interface;
using ClassLib.Model;
using ClassLib.Service;
using BorumProjektstyring.Pages.Inputs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Claims;

namespace BorumProjektstyring.Pages;

public class UgeseddelModel : PageModel
{
    public const string RegularType = "Regular";
    public const string ExtraType = "Extra";

    private readonly ITimeLogRepo _timeLogRepo;
    private readonly IAbsenceRepo _absenceRepo;
    private readonly INoteRepo _noteRepo;
    private readonly ITaskWithInfoRepo _taskRepo;

    private readonly TimeLogFilter _timeLogFilter;

    public UgeseddelModel(
        ITimeLogRepo timeLogRepo,
        ITaskWithInfoRepo taskRepo,
        IAbsenceRepo absenceRepo,
        INoteRepo noteRepo,
        TimeLogFilter timeLogFilter)
    {
        _timeLogRepo = timeLogRepo;
        _taskRepo = taskRepo;
        _absenceRepo = absenceRepo;
        _noteRepo = noteRepo;
        _timeLogFilter = timeLogFilter;
    }

    public int Year { get; private set; }
    public int Week { get; private set; }
    public DateTime WeekStart { get; private set; }
    public DateTime WeekEnd { get; private set; }
    public IReadOnlyList<DateTime> WeekDates { get; private set; } = [];
    public IReadOnlyList<TaskWeekRow> Tasks { get; private set; } = [];
    public List<SelectListItem> ProjectOptions { get; private set; } = [];
    public List<SelectListItem> TaskOptions { get; private set; } = [];
    public IReadOnlyList<VwTaskWithInfo> ProjectTasks { get; private set; } = [];
    public string? SelectedProjectTitle { get; private set; }
    public CultureInfo DanishCulture { get; } = CultureInfo.GetCultureInfo("da-DK");

    [BindProperty(SupportsGet = true)]
    public string? ProjectSearch { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? SelectedProjectId { get; set; }

    [BindProperty]
    [ValidateNever]
    public List<TimeEntryInput> Entries { get; set; } = [];

    [BindProperty]
    [ValidateNever]
    public List<AbsenceInput> Absences { get; set; } = [];

    [BindProperty]
    [ValidateNever]
    public List<TaskNoteInput> TaskNotes { get; set; } = [];


    // TempData property to hold the success message after saving the time entries
    [TempData]
    public string? SuccessMessage { get; set; }

    public IActionResult OnGet(int? year, int? week)
    {
        SetWeek(year, week);
        LoadPage();
        return Page();
    }

    public IActionResult OnPostAddTask(int? taskId, int year, int week, string? projectSearch = null, int? selectedProjectId = null)
    {
        ProjectSearch = projectSearch;
        SelectedProjectId = selectedProjectId;
        SetWeek(year, week);

        // Validate that a task has been selected before proceeding
        if (!taskId.HasValue || taskId.Value <= 0)
        {
            ModelState.AddModelError(string.Empty, "Vælg en opgave før du tilføjer.");
            LoadPage();
            return Page();
        }

        var selectedTaskId = taskId.Value;
        var userId = GetCurrentUserId();
        var task = _taskRepo.GetByTaskId(selectedTaskId);

        if (task is null || !IsAvailableForWeek(task))
        {
            ModelState.AddModelError(string.Empty, "Opgaven kan ikke bruges i den valgte uge.");
            LoadPage();
            return Page();
        }

        // Add zero-hour entries for the selected task for each day of the week, both regular and extra hours.
        foreach (var date in WeekDates)
        {
            _timeLogRepo.Upsert(userId, selectedTaskId, date, RegularType, 0m);
            _timeLogRepo.Upsert(userId, selectedTaskId, date, ExtraType, 0m);
        }

        return RedirectToWeek();
    }

    // When the user submits the form to save the time entries, absences, and task notes, this method is called.
    public IActionResult OnPostSave(int year, int week, string? projectSearch = null, int? selectedProjectId = null)
    {
        ProjectSearch = projectSearch;
        SelectedProjectId = selectedProjectId;
        SetWeek(year, week);

        if (ModelState[string.Empty]?.Errors.Any(error => error.ErrorMessage == "Den valgte uge er ugyldig.") == true)
        {
            LoadPage(
                preserveSubmittedEntries: true,
                preserveSubmittedAbsences: true,
                preserveSubmittedTaskNotes: true);
            return Page();
        }

        var userId = GetCurrentUserId();
        var validEntries = ValidateTimeEntryCollection();
        PrepareAndValidateTaskNotes();
        var validAbsences = ValidateAbsenceCollection();

        // If there are any validation errors, reload the page with the submitted data preserved and display the errors.
        if (!ModelState.IsValid)
        {
            EnsureModelSummaryHasReadableError();
            LoadPage(
                preserveSubmittedEntries: true,
                preserveSubmittedAbsences: true,
                preserveSubmittedTaskNotes: true);
            return Page();
        }

        // Save the validated entries, absences, and task notes to the database.
        SaveEntries(userId, validEntries);
        SaveAbsences(userId, validAbsences);
        SaveTaskNotes(userId);

        SuccessMessage = $"Uge {Week} {Year} er gemt.";
        return RedirectToWeek();
    }

    private void EnsureModelSummaryHasReadableError()
    {
        var hasModelLevelErrors = ModelState
            .Where(item => string.IsNullOrEmpty(item.Key))
            .SelectMany(item => item.Value?.Errors ?? [])
            .Any();

        if (hasModelLevelErrors)
        {
            return;
        }

        var firstFieldError = ModelState
            .Where(item => !string.IsNullOrEmpty(item.Key))
            .SelectMany(item => item.Value?.Errors ?? [])
            .Select(error => error.ErrorMessage)
            .FirstOrDefault(message => !string.IsNullOrWhiteSpace(message));

        if (!string.IsNullOrWhiteSpace(firstFieldError))
        {
            ModelState.AddModelError(string.Empty, firstFieldError);
        }
    }

    // Validate the collection of time entries submitted by the user. This method checks for duplicate entries,
    // validates each entry's properties, and ensures that the associated task is valid for the selected week.
    private List<TimeEntryInput> ValidateTimeEntryCollection()
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var validEntries = new List<TimeEntryInput>();
        var hasShownEntryValidationSummaryError = false;

        for (var entryIndex = 0; entryIndex < Entries.Count; entryIndex++)
        {
            var entry = Entries[entryIndex];
            var key = $"{entry.TaskId}:{entry.Date:yyyy-MM-dd}:{entry.Type}";
            var entryDateKey = $"Entries[{entryIndex}].Date";

            if (!seen.Add(key))
            {
                ModelState.AddModelError(string.Empty, "Ugesedlen indeholder en gentaget tidsregistrering.");
                continue;
            }

            if (entry.Date == default)
            {
                ModelState.AddModelError(entryDateKey, "En tidsregistrering har en ugyldig dato.");

                if (!hasShownEntryValidationSummaryError)
                {
                    ModelState.AddModelError(string.Empty, "En tidsregistrering har en ugyldig dato.");
                    hasShownEntryValidationSummaryError = true;
                }

                continue;
            }

            if (entry.Date.Date < WeekStart || entry.Date.Date > WeekEnd)
            {
                ModelState.AddModelError(entryDateKey, "En dato ligger uden for den valgte uge.");

                if (!hasShownEntryValidationSummaryError)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"En dato ({entry.Date:dd.MM.yyyy}) ligger uden for den valgte uge ({WeekStart:dd.MM.yyyy} - {WeekEnd:dd.MM.yyyy}).");
                    hasShownEntryValidationSummaryError = true;
                }

                continue;
            }

            entry.WeekStart = WeekStart;
            entry.WeekEnd = WeekEnd;
            var errorCount = ModelState.ErrorCount;
            TryValidateModel(entry, $"Entries[{entryIndex}]");

            if (ModelState.ErrorCount > errorCount)
            {
                if (!hasShownEntryValidationSummaryError)
                {
                    var message = ModelState[$"Entries[{entryIndex}].Date"]?.Errors.FirstOrDefault()?.ErrorMessage
                        ?? "En eller flere tidsregistreringer er ugyldige.";

                    ModelState.AddModelError(string.Empty, message);
                    hasShownEntryValidationSummaryError = true;
                }

                continue;
            }

            var task = _taskRepo.GetByTaskId(entry.TaskId);
            if (task is null || !IsAvailableForWeek(task))
            {
                ModelState.AddModelError(string.Empty, "En opgave er ikke gyldig i den valgte uge.");
                continue;
            }

            validEntries.Add(entry);
        }

        return validEntries;
    }


    // This method prepares and validates the task notes submitted by the user. It checks for valid dates,
    // ensures that notes are only added when there are extra hours, and validates each note's properties.
    // We cannot use TaskNoteInput to validate because it requires the ExtraHours property to be set, which is not bound from the form.
    // Also dates must be validated to be within the selected week, which is not part of TaskNoteInput validation.
    // they cannot be bound because we want to prevent users from tampering with the ExtraHours and dates in the form submission.
    private void PrepareAndValidateTaskNotes()
    {
        var summaryMessages = new HashSet<string>(StringComparer.Ordinal);
        var hasShownTaskNoteDateValidationSummaryError = false;
        var taskInfoCache = new Dictionary<int, VwTaskWithInfo?>();

        for (var taskNoteIndex = 0; taskNoteIndex < TaskNotes.Count; taskNoteIndex++)
        {
            var taskNote = TaskNotes[taskNoteIndex];
            var taskNoteDateKey = $"TaskNotes[{taskNoteIndex}].Date";

            if (taskNote.Date == default)
            {
                ModelState.AddModelError(taskNoteDateKey, "En note har en ugyldig dato.");

                if (!hasShownTaskNoteDateValidationSummaryError)
                {
                    ModelState.AddModelError(string.Empty, "En note har en ugyldig dato.");
                    hasShownTaskNoteDateValidationSummaryError = true;
                }
                // Skip further validation for this note since the date is invalid.
                continue;
            }

            if (taskNote.Date.Date < WeekStart || taskNote.Date.Date > WeekEnd)
            {
                ModelState.AddModelError(taskNoteDateKey, "En notedato ligger uden for den valgte uge.");

                if (!hasShownTaskNoteDateValidationSummaryError)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"En notedato ({taskNote.Date:dd.MM.yyyy}) ligger uden for den valgte uge ({WeekStart:dd.MM.yyyy} - {WeekEnd:dd.MM.yyyy}).");
                    hasShownTaskNoteDateValidationSummaryError = true;
                }
                // Skip further validation for this note since the date is outside the selected week.
                continue;
            }

            // Calculate the total extra hours for the task on the specified date by summing up the hours from the Entries collection.
            taskNote.ExtraHours = Entries
                .Where(entry =>
                    entry.TaskId == taskNote.TaskId &&
                    entry.Date.Date == taskNote.Date.Date &&
                    entry.Type == ExtraType)
                .Sum(entry => entry.Hours);
            taskNote.WeekStart = WeekStart;
            taskNote.WeekEnd = WeekEnd;

            // Validate the task note using the built-in validation framework. This will check for any validation attributes defined on the TaskNoteInput class.
            var validationResults = new List<ValidationResult>();
            Validator.TryValidateObject(
                taskNote,
                new ValidationContext(taskNote),
                validationResults,
                validateAllProperties: true);

            // If there are any validation errors, add them to the ModelState with appropriate keys and messages.
            foreach (var validationResult in validationResults)
            {
                var memberNames = validationResult.MemberNames.Any()
                    ? validationResult.MemberNames
                    : Enumerable.Repeat(string.Empty, 1);

                if (!taskInfoCache.TryGetValue(taskNote.TaskId, out var taskInfo))
                {
                    taskInfo = _taskRepo.GetByTaskId(taskNote.TaskId);
                    taskInfoCache[taskNote.TaskId] = taskInfo;
                }

                foreach (var memberName in memberNames)
                {
                    var key = string.IsNullOrEmpty(memberName)
                        ? $"TaskNotes[{taskNoteIndex}]"
                        : $"TaskNotes[{taskNoteIndex}].{memberName}";

                    var message = FormatTaskNoteValidationMessage(taskNote, taskInfo, validationResult.ErrorMessage);
                    ModelState.AddModelError(key, message);

                    if (summaryMessages.Add(message))
                    {
                        ModelState.AddModelError(string.Empty, message);
                    }
                }
            }
        }
    }

    // This method formats the validation messages for task notes to provide more context to the user. It includes details about the task type, location, and task ID
    // in the error message to make it clearer which task the validation error pertains to.
    private static string FormatTaskNoteValidationMessage(TaskNoteInput taskNote, VwTaskWithInfo? taskInfo, string? defaultMessage)
    {
        var taskType = taskInfo?.TaskType?.Trim();
        var address = taskInfo?.LocationAddress?.Trim();
        var taskDisplay = $"{(string.IsNullOrWhiteSpace(taskType) ? "Ukendt opgavetype" : taskType)} - {(string.IsNullOrWhiteSpace(address) ? "Ukendt adresse" : address)} OpgaveId: {taskNote.TaskId}";

        if (string.Equals(defaultMessage, "Der må kun skrives en note til opgave {taskId} den {date}, hvis der er registreret ekstraarbejde.", StringComparison.Ordinal))
        {
            return $"Der må kun skrives en note til opgaven: {taskDisplay}, den {taskNote.Date:dd.MM.yyyy}, hvis der er registreret ekstraarbejde.";
        }

        if ((defaultMessage ?? string.Empty).StartsWith("Der må kun skrives en note", StringComparison.Ordinal))
        {
            return $"Der må kun skrives en note til opgaven: {taskDisplay}, den {taskNote.Date:dd.MM.yyyy}, hvis der er registreret ekstraarbejde.";
        }

        if ((defaultMessage ?? string.Empty).StartsWith("Skriv en note til ekstraarbejdet", StringComparison.Ordinal))
        {
            return $"Skriv en note til ekstraarbejdet på opgaven: {taskDisplay}, den {taskNote.Date:dd.MM.yyyy}.";
        }

        return defaultMessage ?? "Noten er ugyldig.";
    }
    
    // This method validates the collection of absence inputs, ensuring there are no duplicate dates, all dates are within the selected week, and each absence entry is valid.
    private List<AbsenceInput> ValidateAbsenceCollection()
    {
        var seenAbsenceDates = new HashSet<DateTime>();
        var validAbsences = new List<AbsenceInput>();
        var hasShownAbsenceValidationSummaryError = false;

        for (var absenceIndex = 0; absenceIndex < Absences.Count; absenceIndex++)
        {
            var absence = Absences[absenceIndex];
            var absenceDateKey = $"Absences[{absenceIndex}].Date";

            if (!seenAbsenceDates.Add(absence.Date.Date))
            {
                ModelState.AddModelError(string.Empty, "Ugesedlen indeholder et gentaget fravær.");
                continue;
            }

            if (absence.Date == default)
            {
                ModelState.AddModelError(absenceDateKey, "En fraværsregistrering har en ugyldig dato.");

                if (!hasShownAbsenceValidationSummaryError)
                {
                    ModelState.AddModelError(string.Empty, "En fraværsregistrering har en ugyldig dato.");
                    hasShownAbsenceValidationSummaryError = true;
                }

                continue;
            }

            if (absence.Date.Date < WeekStart || absence.Date.Date > WeekEnd)
            {
                ModelState.AddModelError(absenceDateKey, "En fraværsdato ligger uden for den valgte uge.");

                if (!hasShownAbsenceValidationSummaryError)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"En fraværsdato ({absence.Date:dd.MM.yyyy}) ligger uden for den valgte uge ({WeekStart:dd.MM.yyyy} - {WeekEnd:dd.MM.yyyy}).");
                    hasShownAbsenceValidationSummaryError = true;
                }

                continue;
            }

            absence.WeekStart = WeekStart;
            absence.WeekEnd = WeekEnd;
            var errorCount = ModelState.ErrorCount;
            TryValidateModel(absence, $"Absences[{absenceIndex}]");

            if (ModelState.ErrorCount > errorCount)
            {
                if (!hasShownAbsenceValidationSummaryError)
                {
                    var message = ModelState[$"Absences[{absenceIndex}].Date"]?.Errors.FirstOrDefault()?.ErrorMessage
                        ?? "En eller flere fraværsregistreringer er ugyldige.";

                    ModelState.AddModelError(string.Empty, message);
                    hasShownAbsenceValidationSummaryError = true;
                }

                continue;
            }

            if (!string.IsNullOrWhiteSpace(absence.Type) && HasWorkedHoursOnDate(absence.Date))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Der kan ikke registreres fravær på en dag med arbejdstimer.");
                continue;
            }

            validAbsences.Add(absence);
        }

        return validAbsences;
    }

    // Save the entries to the database using the time log repository. 
    private void SaveEntries(int userId, IEnumerable<TimeEntryInput> entries)
    {
        foreach (var entry in entries)
        {
            _timeLogRepo.Upsert(userId, entry.TaskId, entry.Date.Date, entry.Type, entry.Hours);
        }
    }

    private void SaveAbsences(int userId, IEnumerable<AbsenceInput> absences)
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

    private void SaveTaskNotes(int userId)
    {

        // Save or delete task notes based on the extra hours and description.
        // if there are extra hours and a description, save the note.
        // if not, delete the note if it exists.
        foreach (var note in TaskNotes)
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

    // Redirect to the current page with the selected year and week as query parameters.
    private IActionResult RedirectToWeek()
    {
        return RedirectToPage(new
        {
            year = Year,
            week = Week,
            projectSearch = ProjectSearch,
            selectedProjectId = SelectedProjectId
        });
    }

    // Set the Year, Week, WeekStart, WeekEnd, and WeekDates properties based on the provided year and week.
    // this is datetime voodoo magic to get the start and end of the week based on the ISO 8601 standard.
    private void SetWeek(int? year, int? week)
    {
        var today = DateTime.Today;
        var selectedYear = year ?? ISOWeek.GetYear(today);
        var selectedWeek = week ?? ISOWeek.GetWeekOfYear(today);

        if (selectedWeek < 1 || selectedWeek > ISOWeek.GetWeeksInYear(selectedYear))
        {
            selectedYear = ISOWeek.GetYear(today);
            selectedWeek = ISOWeek.GetWeekOfYear(today);
            ModelState.AddModelError(string.Empty, "Den valgte uge er ugyldig.");
        }

        Year = selectedYear;
        Week = selectedWeek;
        WeekStart = ISOWeek.ToDateTime(Year, Week, DayOfWeek.Monday).Date;
        WeekEnd = WeekStart.AddDays(6);
        WeekDates = Enumerable.Range(0, 7).Select(offset => WeekStart.AddDays(offset)).ToList();
    }

    // Load the page data, including time entries, absences, task notes, and available tasks for the selected week.
    private void LoadPage(
        bool preserveSubmittedEntries = false,
        bool preserveSubmittedAbsences = false,
        bool preserveSubmittedTaskNotes = false)
    {
        var submittedEntries = preserveSubmittedEntries
            ? Entries.ToList()
            : [];
        var submittedAbsences = preserveSubmittedAbsences
            ? Absences.ToList()
            : [];
        var submittedTaskNotes = preserveSubmittedTaskNotes
            ? TaskNotes.ToList()
            : [];
        var userId = GetCurrentUserId();
        Entries = [];
        Absences = [];
        TaskNotes = [];
        var viewRows = _timeLogRepo.GetViewForUserAndDateRange(userId, WeekStart, WeekEnd.AddDays(1));
        var savedAbsences = _absenceRepo.GetForUserAndDateRange(userId, WeekStart, WeekEnd.AddDays(1));
        // Get all task notes for the user within the selected week.
        // They are made into a dictionary for quick lookup when populating the TaskNotes list.
        // the key is a combination of TaskId and Date to ensure uniqueness.
        var hoursByTaskDateAndType = viewRows
            .GroupBy(row => CreateHoursKey(row.TaskId, row.Date.Date, row.TimeLogType))
            .ToDictionary(
                group => group.Key,
                group => group.Select(item => item.Hours).FirstOrDefault());
        // Get all task notes for the user within the selected week.
        // They are made into a dictionary for quick lookup when populating the TaskNotes list.
        var noteDescriptionByTaskAndDate = viewRows
            .Where(row =>
                row.TimeLogType == ExtraType &&
                !string.IsNullOrWhiteSpace(row.NoteDescription))
            .GroupBy(row => CreateTaskDayKey(row.TaskId, row.Date.Date))
            .ToDictionary(
                group => group.Key,
                group => group.Select(item => item.NoteDescription).FirstOrDefault());
        // Get all unique task IDs from both the view rows and the submitted entries to ensure that all relevant tasks are included in the display.
        var taskIds = viewRows.Select(row => row.TaskId)
            .Concat(submittedEntries.Select(entry => entry.TaskId))
            .Distinct()
            .ToList();

        var rows = new List<TaskWeekRow>();


        // Could be done in a single query, but this is simpler and the number of tasks is usually small.
        // The max number of tasks is limited by the number of tasks a user can be assigned to in a week, which is usually not very high.
        // Additionally, this approach allows for more granular control over the data and easier debugging.
        foreach (var taskId in taskIds)
        {
            var task = _taskRepo.GetByTaskId(taskId);
            if (task is null || !IsAvailableForWeek(task))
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

            foreach (var date in WeekDates)
            {
                var day = date.Date;
                var regular = submittedEntries.FirstOrDefault(entry =>
                    entry.TaskId == taskId && entry.Date.Date == day && entry.Type == RegularType)?.Hours
                    ?? (hoursByTaskDateAndType.TryGetValue(CreateHoursKey(taskId, day, RegularType), out var regularHours)
                        ? regularHours
                        : 0m);
                var extra = submittedEntries.FirstOrDefault(entry =>
                    entry.TaskId == taskId && entry.Date.Date == day && entry.Type == ExtraType)?.Hours
                    ?? (hoursByTaskDateAndType.TryGetValue(CreateHoursKey(taskId, day, ExtraType), out var extraHours)
                        ? extraHours
                        : 0m);
                row.Days.Add(new TaskDayRow { Date = date, RegularHours = regular, ExtraHours = extra });
                Entries.Add(new TimeEntryInput { TaskId = taskId, Date = date, Type = RegularType, Hours = regular });
                Entries.Add(new TimeEntryInput { TaskId = taskId, Date = date, Type = ExtraType, Hours = extra });
                // Populate the TaskNotes list with existing notes or create new ones for each task and date combination.
                // If there is no existing note for the task and date, a new TaskNoteInput is created with the relevant details.
                TaskNotes.Add(
                    submittedTaskNotes.FirstOrDefault(note =>
                        note.TaskId == taskId && note.Date.Date == date.Date)
                    ?? new TaskNoteInput
                    {
                        TaskId = taskId,
                        Date = date,
                        ExtraHours = extra,
                        WeekStart = WeekStart,
                        WeekEnd = WeekEnd,
                        // If there is an existing note description for the task and date, use it; otherwise, set it to null.
                        Description = noteDescriptionByTaskAndDate.TryGetValue(CreateTaskDayKey(taskId, day), out var noteDescription)
                            ? noteDescription
                            : null
                    });
            }


            // Add the populated row to the list of rows to be displayed on the page.
            rows.Add(row);
        }

        Tasks = rows;
        Absences = WeekDates
            .Select(date => submittedAbsences.FirstOrDefault(absence => absence.Date.Date == date.Date)
                ?? ToAbsenceInput(savedAbsences.FirstOrDefault(absence => absence.Date.Date == date.Date), date))
            .ToList();

        var matchingTasks = _taskRepo.SearchAvailableForWeek(null, WeekStart, WeekEnd).ToList();
        var availableProjectIds = matchingTasks
            .Select(task => task.ProjectId)
            .ToHashSet();

        var filteredProjects = _timeLogFilter
            .GetFilteredAndSortedProjects(ProjectSearch)
            .Where(project => availableProjectIds.Contains(project.ProjectId))
            .ToList();

        ProjectOptions = filteredProjects
            .Select(project => new SelectListItem
            {
                Value = project.ProjectId.ToString(),
                Text = $"{project.Customer?.Name ?? "Ingen kunde"} - #{project.ProjectId} {project.ProjectTitle}",
                Selected = SelectedProjectId.HasValue && project.ProjectId == SelectedProjectId.Value
            })
            .ToList();

        if (SelectedProjectId.HasValue && !filteredProjects.Any(project => project.ProjectId == SelectedProjectId.Value))
        {
            SelectedProjectId = null;
        }

        if (SelectedProjectId.HasValue)
        {
            var selectedProjectId = SelectedProjectId.Value;
            var projectTasks = matchingTasks
                .Where(task => task.ProjectId == selectedProjectId)
                .OrderBy(task => task.TaskType)
                .ThenBy(task => task.TaskStartDate)
                .ToList();

            ProjectTasks = projectTasks;
            TaskOptions = projectTasks
                .Select(task => new SelectListItem
                {
                    Value = task.TaskId.ToString(),
                    Text = $"#{task.TaskId} {task.TaskType} ({task.LocationAddress})"
                })
                .ToList();

            SelectedProjectTitle = filteredProjects.FirstOrDefault(project => project.ProjectId == selectedProjectId)?.ProjectTitle
                ?? projectTasks.FirstOrDefault()?.ProjectTitle;
        }
        else
        {
            ProjectTasks = [];
            TaskOptions = [];
            SelectedProjectTitle = null;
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

    private bool HasWorkedHoursOnDate(DateTime date)
    {
        var submittedEntriesForDate = Entries
            .Where(entry => entry.Date.Date == date.Date)
            .ToList();

        if (submittedEntriesForDate.Count > 0)
        {
            return submittedEntriesForDate.Any(entry => entry.Hours > 0);
        }

        var userId = GetCurrentUserId();
        return _timeLogRepo
            .GetForUserAndDateRange(userId, date.Date, date.Date.AddDays(1))
            .Any(log => log.Hours > 0);
    }

    private static AbsenceInput ToAbsenceInput(Absence? absence, DateTime date)
    {
        return new AbsenceInput
        {
            Date = date,
            Type = absence?.Discriminator,
            Description = absence?.Description
        };
    }

    private bool IsAvailableForWeek(VwTaskWithInfo task)
    {
        return task.TaskStartDate.Date <= WeekEnd &&
            (task.TaskEndDate is null || task.TaskEndDate.Value.Date >= WeekStart);
    }

    private int GetCurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(value, out var userId))
        {
            throw new InvalidOperationException("Den aktuelle bruger har ikke et gyldigt bruger-id.");
        }

        return userId;
    }

    public sealed class TaskWeekRow
    {
        public int TaskId { get; init; }
        public string ProjectTitle { get; init; } = string.Empty;
        public string TaskDescription { get; init; } = string.Empty;
        public string LocationAddress { get; init; } = string.Empty;
        public List<TaskDayRow> Days { get; } = [];
        public decimal WeeklyTotal => Days.Sum(day => day.Total);
    }

    public sealed class TaskDayRow
    {
        public DateTime Date { get; init; }
        public decimal RegularHours { get; init; }
        public decimal ExtraHours { get; init; }
        public decimal Total => RegularHours + ExtraHours;
    }
}
