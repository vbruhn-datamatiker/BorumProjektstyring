using ClassLib.Interface;
using ClassLib.Model;
using ClassLib.Service;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Globalization;
using System.Security.Claims;

namespace BorumProjektstyring.Pages;

public class UgeseddelModel : PageModel
{
    public const string RegularType = "Regular";
    public const string ExtraType = "Extra";

    private readonly ITimeLogRepo _timeLogRepo;
    private readonly IAbsenceRepo _absenceRepo;
    private readonly ITaskWithInfoRepo _taskRepo;

    private readonly TimeLogFilter _timeLogFilter;

    public UgeseddelModel(
        ITimeLogRepo timeLogRepo,
        ITaskWithInfoRepo taskRepo,
        IAbsenceRepo absenceRepo,
        TimeLogFilter timeLogFilter)
    {
        _timeLogRepo = timeLogRepo;
        _taskRepo = taskRepo;
        _absenceRepo = absenceRepo;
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
    public List<TimeEntryInput> Entries { get; set; } = [];

    [BindProperty]
    public List<AbsenceInput> Absences { get; set; } = [];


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

        foreach (var date in WeekDates)
        {
            _timeLogRepo.Upsert(userId, selectedTaskId, date, RegularType, 0m);
            _timeLogRepo.Upsert(userId, selectedTaskId, date, ExtraType, 0m);
        }

        return RedirectToPage(new { year = Year, week = Week, projectSearch = ProjectSearch, selectedProjectId = SelectedProjectId });
    }

    public IActionResult OnPostSave(int year, int week, string? projectSearch = null, int? selectedProjectId = null)
    {
        ProjectSearch = projectSearch;
        SelectedProjectId = selectedProjectId;
        SetWeek(year, week);
        var userId = GetCurrentUserId();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var validEntries = new List<TimeEntryInput>();

        foreach (var entry in Entries)
        {
            var key = $"{entry.TaskId}:{entry.Date:yyyy-MM-dd}:{entry.Type}";

            if (!seen.Add(key))
            {
                ModelState.AddModelError(string.Empty, "Ugesedlen indeholder en gentaget tidsregistrering.");
                continue;
            }

            if (!IsValidEntry(entry))
            {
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

        var seenAbsenceDates = new HashSet<DateTime>();
        var validAbsences = new List<AbsenceInput>();

        foreach (var absence in Absences)
        {
            if (!seenAbsenceDates.Add(absence.Date.Date))
            {
                ModelState.AddModelError(string.Empty, "Ugesedlen indeholder et gentaget fravær.");
                continue;
            }

            if (!IsValidAbsence(absence))
            {
                continue;
            }

            validAbsences.Add(absence);
        }

        if (!ModelState.IsValid)
        {
            LoadPage(preserveSubmittedEntries: true, preserveSubmittedAbsences: true);
            return Page();
        }

        foreach (var entry in validEntries)
        {
            _timeLogRepo.Upsert(userId, entry.TaskId, entry.Date.Date, entry.Type, entry.Hours);
        }

        foreach (var absence in validAbsences)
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

        SuccessMessage = $"Uge {Week} {Year} er gemt.";
        return RedirectToPage(new { year = Year, week = Week, projectSearch = ProjectSearch, selectedProjectId = SelectedProjectId });
    }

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

    private void LoadPage(
        bool preserveSubmittedEntries = false,
        bool preserveSubmittedAbsences = false)
    {
        var submittedEntries = preserveSubmittedEntries
            ? Entries.ToList()
            : [];
        var submittedAbsences = preserveSubmittedAbsences
            ? Absences.ToList()
            : [];
        var userId = GetCurrentUserId();
        Entries = [];
        Absences = [];
        var logs = _timeLogRepo.GetForUserAndDateRange(userId, WeekStart, WeekEnd.AddDays(1));
        var savedAbsences = _absenceRepo.GetForUserAndDateRange(userId, WeekStart, WeekEnd.AddDays(1));
        var taskIds = logs.Select(log => log.TaskId)
            .Concat(submittedEntries.Select(entry => entry.TaskId))
            .Distinct()
            .ToList();
        var rows = new List<TaskWeekRow>();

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
                var regular = submittedEntries.FirstOrDefault(entry =>
                    entry.TaskId == taskId && entry.Date.Date == date && entry.Type == RegularType)?.Hours
                    ?? logs.FirstOrDefault(log => log.TaskId == taskId && log.Date.Date == date && log.Type == RegularType)?.Hours
                    ?? 0m;
                var extra = submittedEntries.FirstOrDefault(entry =>
                    entry.TaskId == taskId && entry.Date.Date == date && entry.Type == ExtraType)?.Hours
                    ?? logs.FirstOrDefault(log => log.TaskId == taskId && log.Date.Date == date && log.Type == ExtraType)?.Hours
                    ?? 0m;
                row.Days.Add(new TaskDayRow { Date = date, RegularHours = regular, ExtraHours = extra });
                Entries.Add(new TimeEntryInput { TaskId = taskId, Date = date, Type = RegularType, Hours = regular });
                Entries.Add(new TimeEntryInput { TaskId = taskId, Date = date, Type = ExtraType, Hours = extra });
            }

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

    private bool IsValidEntry(TimeEntryInput entry)
    {
        if (entry.Date.Date < WeekStart || entry.Date.Date > WeekEnd)
        {
            ModelState.AddModelError(string.Empty, "En dato ligger uden for den valgte uge.");
        }

        if (entry.Type is not RegularType and not ExtraType)
        {
            ModelState.AddModelError(string.Empty, "Tidsregistreringens type er ugyldig.");
        }

        if (entry.Hours < 0 || entry.Hours > 24)
        {
            ModelState.AddModelError(string.Empty, "Antallet af timer skal være mellem 0 og 24.");
        }

        return ModelState.IsValid;
    }

    private bool IsValidAbsence(AbsenceInput absence)
    {
        if (absence.Date.Date < WeekStart || absence.Date.Date > WeekEnd)
        {
            ModelState.AddModelError(string.Empty, "En fraværsdato ligger uden for den valgte uge.");
        }

        if (!string.IsNullOrWhiteSpace(absence.Type) &&
            absence.Type is not AbsenceTypes.Sickness and not AbsenceTypes.Vacation)
        {
            ModelState.AddModelError(string.Empty, "Fraværstypen er ugyldig.");
        }

        if (!string.IsNullOrWhiteSpace(absence.Type) && HasWorkedHoursOnDate(absence.Date))
        {
            ModelState.AddModelError(string.Empty, "Der kan ikke registreres fravær på en dag med arbejdstimer.");
        }

        return ModelState.IsValid;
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

    public sealed class AbsenceInput
    {
        public DateTime Date { get; set; }
        public string? Type { get; set; }
        public string? Description { get; set; }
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

    public sealed class TimeEntryInput
    {
        public int TaskId { get; set; }
        public DateTime Date { get; set; }
        public string Type { get; set; } = string.Empty;
        public decimal Hours { get; set; }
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
