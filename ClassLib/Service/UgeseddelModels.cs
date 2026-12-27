using ClassLib.Model;
using ClassLib.Security;

namespace ClassLib.Service;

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

public sealed class UgeseddelWeekData
{
    public IReadOnlyList<TaskWeekRow> Tasks { get; init; } = [];
    public IReadOnlyList<PreparedTaskNote> TaskNotes { get; init; } = [];
    public IReadOnlyList<AbsenceSubmission> Absences { get; init; } = [];
    public IReadOnlyList<Project> FilteredProjects { get; init; } = [];
    public int? SelectedProjectId { get; init; }
    public IReadOnlyList<VwTaskWithInfo> ProjectTasks { get; init; } = [];
    public string? SelectedProjectTitle { get; init; }
}

