namespace ClassLib.Security;

public sealed record TimeEntrySubmission(int TaskId, DateTime Date, string Type, decimal Hours);

public sealed record AbsenceSubmission(DateTime Date, string? Type, string? Description);

public sealed record TaskNoteSubmission(int TaskId, DateTime Date, string? Description);

public sealed record PreparedTaskNote(int TaskId, DateTime Date, decimal ExtraHours, string? Description);

public sealed record UgeseddelValidationError(string Key, string Message);

public sealed class ValidatedWeek
{
    public int Year { get; init; }
    public int Week { get; init; }
    public DateTime WeekStart { get; init; }
    public DateTime WeekEnd { get; init; }
    public IReadOnlyList<DateTime> WeekDates { get; init; } = [];
    public bool IsValid { get; init; }
    public string? ErrorMessage { get; init; }
}

public sealed class UgeseddelValidationResult
{
    public List<TimeEntrySubmission> ValidEntries { get; init; } = [];
    public List<AbsenceSubmission> ValidAbsences { get; init; } = [];
    public List<PreparedTaskNote> PreparedTaskNotes { get; init; } = [];
    public List<UgeseddelValidationError> Errors { get; init; } = [];
    public bool IsValid => Errors.Count == 0;
}
