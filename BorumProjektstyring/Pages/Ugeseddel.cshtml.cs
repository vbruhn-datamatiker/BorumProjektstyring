using ClassLib.Interface;
using ClassLib.Model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Globalization;
using System.Security.Claims;

namespace BorumProjektstyring.Pages;

public class UgeseddelModel : PageModel
{
    public const string RegularType = "Regular";
    public const string ExtraType = "Extra";

    private readonly ITimeLogRepo _timeLogRepo;
    private readonly ITaskWithInfoRepo _taskRepo;

    public UgeseddelModel(ITimeLogRepo timeLogRepo, ITaskWithInfoRepo taskRepo)
    {
        _timeLogRepo = timeLogRepo;
        _taskRepo = taskRepo;
    }

    public int Year { get; private set; }
    public int Week { get; private set; }
    public DateTime WeekStart { get; private set; }
    public DateTime WeekEnd { get; private set; }
    public IReadOnlyList<DateTime> WeekDates { get; private set; } = [];
    public IReadOnlyList<TaskWeekRow> Tasks { get; private set; } = [];
    public IReadOnlyList<ProjectSearchResult> ProjectResults { get; private set; } = [];
    public IReadOnlyList<VwTaskWithInfo> ProjectTasks { get; private set; } = [];
    public string? SelectedProjectTitle { get; private set; }
    public CultureInfo DanishCulture { get; } = CultureInfo.GetCultureInfo("da-DK");

    [BindProperty(SupportsGet = true)]
    public string? ProjectSearch { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? SelectedProjectId { get; set; }

    [BindProperty]
    public List<TimeEntryInput> Entries { get; set; } = [];


    // TempData property to hold the success message after saving the time entries
    [TempData]
    public string? SuccessMessage { get; set; }

    public IActionResult OnGet(int? year, int? week)
    {
        SetWeek(year, week);
        LoadPage();
        return Page();
    }

    public IActionResult OnPostAddTask(int taskId, int year, int week, string? projectSearch = null, int? selectedProjectId = null)
    {
        ProjectSearch = projectSearch;
        SelectedProjectId = selectedProjectId;
        SetWeek(year, week);
        var userId = GetCurrentUserId();
        var task = _taskRepo.GetByTaskId(taskId);

        if (task is null || !IsAvailableForWeek(task))
        {
            ModelState.AddModelError(string.Empty, "Opgaven kan ikke bruges i den valgte uge.");
            LoadPage();
            return Page();
        }

        foreach (var date in WeekDates)
        {
            _timeLogRepo.Upsert(userId, taskId, date, RegularType, 0m);
            _timeLogRepo.Upsert(userId, taskId, date, ExtraType, 0m);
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

        if (!ModelState.IsValid)
        {
            LoadPage(preserveSubmittedEntries: true);
            return Page();
        }

        foreach (var entry in validEntries)
        {
            _timeLogRepo.Upsert(userId, entry.TaskId, entry.Date.Date, entry.Type, entry.Hours);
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

    private void LoadPage(bool preserveSubmittedEntries = false)
    {
        var submittedEntries = preserveSubmittedEntries
            ? Entries.ToList()
            : [];
        var userId = GetCurrentUserId();
        Entries = [];
        var logs = _timeLogRepo.GetForUserAndDateRange(userId, WeekStart, WeekEnd.AddDays(1));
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
        // The picker is intentionally two-step: first search projects, then show all
        // available tasks for the selected project. Query-string state makes the
        // selection bookmarkable and keeps it through normal page redirects.
        var matchingTasks = _taskRepo.SearchAvailableForWeek(ProjectSearch, WeekStart, WeekEnd);
        ProjectResults = matchingTasks
            .GroupBy(task => new { task.ProjectId, task.ProjectTitle })
            .OrderBy(project => project.Key.ProjectTitle)
            .Select(project => new ProjectSearchResult
            {
                ProjectId = project.Key.ProjectId,
                ProjectTitle = project.Key.ProjectTitle,
                TaskCount = project.Count()
            })
            .ToList();

        if (SelectedProjectId.HasValue)
        {
            // Do not let the project search term hide tasks after a project is selected.
            var projectTasks = _taskRepo.SearchAvailableForWeek(null, WeekStart, WeekEnd)
                .Where(task => task.ProjectId == SelectedProjectId.Value)
                .OrderBy(task => task.TaskType)
                .ThenBy(task => task.TaskStartDate)
                .ToList();

            ProjectTasks = projectTasks;
            SelectedProjectTitle = projectTasks.FirstOrDefault()?.ProjectTitle;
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

    public sealed class TimeEntryInput
    {
        public int TaskId { get; set; }
        public DateTime Date { get; set; }
        public string Type { get; set; } = string.Empty;
        public decimal Hours { get; set; }
    }

    public sealed class ProjectSearchResult
    {
        public int ProjectId { get; init; }
        public string ProjectTitle { get; init; } = string.Empty;
        public int TaskCount { get; init; }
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
