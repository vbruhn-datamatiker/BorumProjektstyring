using BorumProjektstyring.Pages.Inputs;
using ClassLib.Model;
using ClassLib.Security;
using ClassLib.Service;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Globalization;

namespace BorumProjektstyring.Pages;

public class UgeseddelModel : PageModel
{
    public const string RegularType = TimeLog.RegularType;
    public const string ExtraType = TimeLog.ExtraType;

    private readonly UgeseddelService _ugeseddelService;

    public UgeseddelModel(UgeseddelService ugeseddelService)
    {
        _ugeseddelService = ugeseddelService;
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
    public List<TimeEntryInput> Entries { get; set; } = [];

    [BindProperty]
    public List<AbsenceInput> Absences { get; set; } = [];

    [BindProperty]
    public List<TaskNoteInput> TaskNotes { get; set; } = [];

    // TempData property to hold the success message after saving the time entries
    [TempData]
    public string? SuccessMessage { get; set; }

    public IActionResult OnGet(int? year, int? week)
    {
        var validatedWeek = SetWeek(year, week);
        LoadPage(validatedWeek);
        return Page();
    }

    public IActionResult OnPostAddTask(int? taskId, int year, int week)
    {
        var validatedWeek = SetWeek(year, week);
        var userId = _ugeseddelService.GetCurrentUserId(User);

        if (!_ugeseddelService.TryAddTaskToWeek(userId, taskId, validatedWeek, out var errorMessage))
        {
            ModelState.AddModelError(string.Empty, errorMessage!);
            LoadPage(validatedWeek);
            return Page();
        }

        return RedirectToWeek();
    }

    #region OnPostSave

    // When the user submits the form to save the time entries, absences, and task notes, this method is called.
    public IActionResult OnPostSave(int year, int week)
    {
        var validatedWeek = SetWeek(year, week);

        if (!validatedWeek.IsValid)
        {
            LoadPage(
                validatedWeek,
                preserveSubmittedEntries: true,
                preserveSubmittedAbsences: true,
                preserveSubmittedTaskNotes: true);
            return Page();
        }

        var userId = _ugeseddelService.GetCurrentUserId(User);
        var entrySubmissions = ToEntrySubmissions(Entries);
        var taskNoteSubmissions = ToTaskNoteSubmissions(TaskNotes);
        var absenceSubmissions = ToAbsenceSubmissions(Absences);

        var validationResult = _ugeseddelService.ValidateSubmission(
            userId,
            WeekStart,
            WeekEnd,
            entrySubmissions,
            taskNoteSubmissions,
            absenceSubmissions);

        foreach (var error in validationResult.Errors)
        {
            ModelState.AddModelError(error.Key, error.Message);
        }

        // If there are any validation errors, reload the page with the submitted data preserved and display the errors.
        if (!ModelState.IsValid)
        {
            EnsureModelSummaryHasReadableError();
            LoadPage(
                validatedWeek,
                preserveSubmittedEntries: true,
                preserveSubmittedAbsences: true,
                preserveSubmittedTaskNotes: true);
            return Page();
        }

        // Save the validated entries, absences, and task notes to the database.
        _ugeseddelService.SaveValidatedSubmission(userId, validationResult);

        SuccessMessage = $"Uge {Week} {Year} er gemt.";
        return RedirectToWeek();
    }

    #endregion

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

    // Set the Year, Week, WeekStart, WeekEnd, and WeekDates properties based on the validated ISO 8601 week.
    private ValidatedWeek SetWeek(int? year, int? week)
    {
        var validatedWeek = _ugeseddelService.ValidateWeek(year, week);
        if (!validatedWeek.IsValid && !string.IsNullOrWhiteSpace(validatedWeek.ErrorMessage))
        {
            ModelState.AddModelError(string.Empty, validatedWeek.ErrorMessage);
        }

        Year = validatedWeek.Year;
        Week = validatedWeek.Week;
        WeekStart = validatedWeek.WeekStart;
        WeekEnd = validatedWeek.WeekEnd;
        WeekDates = validatedWeek.WeekDates;

        return validatedWeek;
    }

    // Load the page data, including time entries, absences, task notes, and available tasks for the selected week.
    private void LoadPage(
        ValidatedWeek week,
        bool preserveSubmittedEntries = false,
        bool preserveSubmittedAbsences = false,
        bool preserveSubmittedTaskNotes = false)
    {
        var submittedEntries = preserveSubmittedEntries
            ? ToEntrySubmissions(Entries)
            : [];
        var submittedAbsences = preserveSubmittedAbsences
            ? ToAbsenceSubmissions(Absences)
            : [];
        var submittedTaskNotes = preserveSubmittedTaskNotes
            ? ToTaskNoteSubmissions(TaskNotes)
            : [];

        var userId = _ugeseddelService.GetCurrentUserId(User);
        var weekData = _ugeseddelService.LoadWeek(
            userId,
            week,
            ProjectSearch,
            SelectedProjectId,
            submittedEntries,
            submittedAbsences,
            submittedTaskNotes);

        Tasks = weekData.Tasks;
        TaskNotes = weekData.TaskNotes
            .Select(note => new TaskNoteInput
            {
                TaskId = note.TaskId,
                Date = note.Date,
                Description = note.Description
            })
            .ToList();
        Absences = weekData.Absences
            .Select(absence => new AbsenceInput
            {
                Date = absence.Date,
                Type = absence.Type,
                Description = absence.Description
            })
            .ToList();

        SelectedProjectId = weekData.SelectedProjectId;
        ProjectTasks = weekData.ProjectTasks;
        SelectedProjectTitle = weekData.SelectedProjectTitle;

        ProjectOptions = weekData.FilteredProjects
            .Select(project => new SelectListItem
            {
                Value = project.ProjectId.ToString(),
                Text = $"{project.Customer?.Name ?? "Ingen kunde"} - #{project.ProjectId} {project.ProjectTitle}",
                Selected = SelectedProjectId.HasValue && project.ProjectId == SelectedProjectId.Value
            })
            .ToList();

        TaskOptions = weekData.ProjectTasks
            .Select(task => new SelectListItem
            {
                Value = task.TaskId.ToString(),
                Text = $"#{task.TaskId} {task.TaskType} ({task.LocationAddress})"
            })
            .ToList();
    }

    private static List<TimeEntrySubmission> ToEntrySubmissions(IEnumerable<TimeEntryInput> entries)
    {
        return entries
            .Select(entry => new TimeEntrySubmission(entry.TaskId, entry.Date, entry.Type ?? string.Empty, entry.Hours))
            .ToList();
    }

    private static List<TaskNoteSubmission> ToTaskNoteSubmissions(IEnumerable<TaskNoteInput> taskNotes)
    {
        return taskNotes
            .Select(note => new TaskNoteSubmission(note.TaskId, note.Date, note.Description))
            .ToList();
    }

    private static List<AbsenceSubmission> ToAbsenceSubmissions(IEnumerable<AbsenceInput> absences)
    {
        return absences
            .Select(absence => new AbsenceSubmission(absence.Date, absence.Type, absence.Description))
            .ToList();
    }
}
