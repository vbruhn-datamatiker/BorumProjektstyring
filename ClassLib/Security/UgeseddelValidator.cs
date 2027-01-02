using ClassLib.Interface;
using ClassLib.Model;
using System.Globalization;
using System.Security.Claims;

namespace ClassLib.Security;

public sealed class UgeseddelValidator
{
    public const string InvalidWeekErrorMessage = "Den valgte uge er ugyldig.";

    private readonly ITaskWithInfoRepo _taskRepo;
    private readonly ITimeLogRepo _timeLogRepo;

    public UgeseddelValidator(
        ITaskWithInfoRepo taskRepo,
        ITimeLogRepo timeLogRepo)
    {
        _taskRepo = taskRepo;
        _timeLogRepo = timeLogRepo;
    }

    public int GetCurrentUserId(ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(value, out var userId))
        {
            throw new InvalidOperationException("Den aktuelle bruger har ikke et gyldigt bruger-id.");
        }

        return userId;
    }

    public ValidatedWeek ValidateWeek(int? year, int? week, DateTime? referenceDate = null)
    {
        var today = (referenceDate ?? DateTime.Today).Date;
        var selectedYear = year ?? ISOWeek.GetYear(today);
        var selectedWeek = week ?? ISOWeek.GetWeekOfYear(today);
        var isValid = true;
        string? errorMessage = null;

        if (selectedYear < 1 || selectedYear > 9999 ||
            selectedWeek < 1 || selectedWeek > ISOWeek.GetWeeksInYear(selectedYear))
        {
            selectedYear = ISOWeek.GetYear(today);
            selectedWeek = ISOWeek.GetWeekOfYear(today);
            isValid = false;
            errorMessage = InvalidWeekErrorMessage;
        }

        var weekStart = ISOWeek.ToDateTime(selectedYear, selectedWeek, DayOfWeek.Monday).Date;
        var weekEnd = weekStart.AddDays(6);
        var weekDates = Enumerable.Range(0, 7).Select(offset => weekStart.AddDays(offset)).ToList();

        return new ValidatedWeek
        {
            Year = selectedYear,
            Week = selectedWeek,
            WeekStart = weekStart,
            WeekEnd = weekEnd,
            WeekDates = weekDates,
            IsValid = isValid,
            ErrorMessage = errorMessage
        };
    }

    public static bool IsDateWithinWeek(DateTime date, DateTime weekStart, DateTime weekEnd)
    {
        return date.Date >= weekStart.Date && date.Date <= weekEnd.Date;
    }

    public bool IsTaskAvailableForWeek(VwTaskWithInfo task, DateTime weekStart, DateTime weekEnd)
    {
        return task.TaskStartDate.Date <= weekEnd.Date &&
            (task.TaskEndDate is null || task.TaskEndDate.Value.Date >= weekStart.Date);
    }

    public bool TryValidateTaskForWeek(
        int? taskId,
        DateTime weekStart,
        DateTime weekEnd,
        out int selectedTaskId,
        out string? errorMessage)
    {
        if (!taskId.HasValue || taskId.Value <= 0)
        {
            selectedTaskId = 0;
            errorMessage = "Vælg en opgave før du tilføjer.";
            return false;
        }

        selectedTaskId = taskId.Value;
        var task = _taskRepo.GetByTaskId(selectedTaskId);

        if (task is null || !IsTaskAvailableForWeek(task, weekStart, weekEnd))
        {
            errorMessage = "Opgaven kan ikke bruges i den valgte uge.";
            return false;
        }

        errorMessage = null;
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
        var errors = new List<UgeseddelValidationError>();
        var validEntries = ValidateTimeEntryCollection(entries, weekStart, weekEnd, errors);
        var preparedTaskNotes = PrepareAndValidateTaskNotes(taskNotes, entries, weekStart, weekEnd, errors);
        var validAbsences = ValidateAbsenceCollection(userId, absences, entries, weekStart, weekEnd, errors);

        return new UgeseddelValidationResult
        {
            ValidEntries = validEntries,
            ValidAbsences = validAbsences,
            PreparedTaskNotes = preparedTaskNotes,
            Errors = errors
        };
    }

    // Validate the collection of time entries submitted by the user. Checks for duplicates,
    // valid dates within the selected week, TimeLog property rules, and task availability.
    private List<TimeEntrySubmission> ValidateTimeEntryCollection(
        IList<TimeEntrySubmission> entries,
        DateTime weekStart,
        DateTime weekEnd,
        List<UgeseddelValidationError> errors)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var validEntries = new List<TimeEntrySubmission>();
        var hasShownEntryValidationSummaryError = false;

        for (var entryIndex = 0; entryIndex < entries.Count; entryIndex++)
        {
            var entry = entries[entryIndex];
            var key = $"{entry.TaskId}:{entry.Date:yyyy-MM-dd}:{entry.Type}";
            var entryDateKey = $"Entries[{entryIndex}].Date";

            if (!seen.Add(key))
            {
                errors.Add(new UgeseddelValidationError(
                    string.Empty,
                    "Ugesedlen indeholder en gentaget tidsregistrering."));
                continue;
            }

            if (entry.Date == default)
            {
                errors.Add(new UgeseddelValidationError(
                    entryDateKey,
                    "En tidsregistrering har en ugyldig dato."));

                if (!hasShownEntryValidationSummaryError)
                {
                    errors.Add(new UgeseddelValidationError(
                        string.Empty,
                        "En tidsregistrering har en ugyldig dato."));
                    hasShownEntryValidationSummaryError = true;
                }

                continue;
            }

            if (!IsDateWithinWeek(entry.Date, weekStart, weekEnd))
            {
                errors.Add(new UgeseddelValidationError(
                    entryDateKey,
                    "En dato ligger uden for den valgte uge."));

                if (!hasShownEntryValidationSummaryError)
                {
                    errors.Add(new UgeseddelValidationError(
                        string.Empty,
                        $"En dato ({entry.Date:dd.MM.yyyy}) ligger uden for den valgte uge ({weekStart:dd.MM.yyyy} - {weekEnd:dd.MM.yyyy})."));
                    hasShownEntryValidationSummaryError = true;
                }

                continue;
            }

            var hasPropertyErrors = false;
            if (entry.TaskId < 1)
            {
                errors.Add(new UgeseddelValidationError($"Entries[{entryIndex}].TaskId", "Opgaven er ugyldig."));
                hasPropertyErrors = true;
            }
            else
            {
                if (!TimeLog.IsValidType(entry.Type))
                {
                    errors.Add(new UgeseddelValidationError(
                        $"Entries[{entryIndex}].Type",
                        "Tidsregistreringens type er ugyldig."));
                    hasPropertyErrors = true;
                }

                if (!TimeLog.IsValidHours(entry.Hours))
                {
                    errors.Add(new UgeseddelValidationError(
                        $"Entries[{entryIndex}].Hours",
                        "Antallet af timer skal være mellem 0 og 24."));
                    hasPropertyErrors = true;
                }
            }

            if (hasPropertyErrors)
            {
                if (!hasShownEntryValidationSummaryError)
                {
                    errors.Add(new UgeseddelValidationError(
                        string.Empty,
                        "En eller flere tidsregistreringer er ugyldige."));
                    hasShownEntryValidationSummaryError = true;
                }

                continue;
            }

            var task = _taskRepo.GetByTaskId(entry.TaskId);
            if (task is null || !IsTaskAvailableForWeek(task, weekStart, weekEnd))
            {
                errors.Add(new UgeseddelValidationError(
                    string.Empty,
                    "En opgave er ikke gyldig i den valgte uge."));
                continue;
            }

            validEntries.Add(entry);
        }

        return validEntries;
    }

    // Prepares and validates the task notes submitted by the user. Checks for valid dates,
    // computes ExtraHours server-side to prevent form tampering, and applies Note rules.
    private List<PreparedTaskNote> PrepareAndValidateTaskNotes(
        IList<TaskNoteSubmission> taskNotes,
        IList<TimeEntrySubmission> entries,
        DateTime weekStart,
        DateTime weekEnd,
        List<UgeseddelValidationError> errors)
    {
        var preparedNotes = new List<PreparedTaskNote>(taskNotes.Count);
        var summaryMessages = new HashSet<string>(StringComparer.Ordinal);
        var hasShownTaskNoteDateValidationSummaryError = false;
        var taskInfoCache = new Dictionary<int, VwTaskWithInfo?>();

        for (var taskNoteIndex = 0; taskNoteIndex < taskNotes.Count; taskNoteIndex++)
        {
            var taskNote = taskNotes[taskNoteIndex];
            var taskNoteDateKey = $"TaskNotes[{taskNoteIndex}].Date";

            if (taskNote.Date == default)
            {
                errors.Add(new UgeseddelValidationError(
                    taskNoteDateKey,
                    "En note har en ugyldig dato."));

                if (!hasShownTaskNoteDateValidationSummaryError)
                {
                    errors.Add(new UgeseddelValidationError(
                        string.Empty,
                        "En note har en ugyldig dato."));
                    hasShownTaskNoteDateValidationSummaryError = true;
                }

                continue;
            }

            if (!IsDateWithinWeek(taskNote.Date, weekStart, weekEnd))
            {
                errors.Add(new UgeseddelValidationError(
                    taskNoteDateKey,
                    "En notedato ligger uden for den valgte uge."));

                if (!hasShownTaskNoteDateValidationSummaryError)
                {
                    errors.Add(new UgeseddelValidationError(
                        string.Empty,
                        $"En notedato ({taskNote.Date:dd.MM.yyyy}) ligger uden for den valgte uge ({weekStart:dd.MM.yyyy} - {weekEnd:dd.MM.yyyy})."));
                    hasShownTaskNoteDateValidationSummaryError = true;
                }

                continue;
            }

            var extraHours = entries
                .Where(entry =>
                    entry.TaskId == taskNote.TaskId &&
                    entry.Date.Date == taskNote.Date.Date &&
                    entry.Type == TimeLog.ExtraType)
                .Sum(entry => entry.Hours);

            preparedNotes.Add(new PreparedTaskNote(
                taskNote.TaskId,
                taskNote.Date,
                extraHours,
                taskNote.Description));

            var noteFieldErrors = new List<(string MemberName, string Message)>();

            if (taskNote.TaskId < 1)
            {
                noteFieldErrors.Add(("TaskId", "Opgaven er ugyldig."));
            }

            if (!Note.IsValidDailyExtraWorkDescriptionLength(taskNote.Description))
            {
                noteFieldErrors.Add(("Description", "Noten må højst fylde 2000 tegn."));
            }

            if (noteFieldErrors.Count == 0 &&
                Note.RequiresDescriptionForExtraWork(extraHours, taskNote.Description))
            {
                noteFieldErrors.Add((
                    "Description",
                    $"Skriv en note til ekstraarbejdet på opgave {taskNote.TaskId} den {taskNote.Date:dd.MM.yyyy}."));
            }
            else if (noteFieldErrors.Count == 0 &&
                Note.HasDescriptionWithoutExtraWork(extraHours, taskNote.Description))
            {
                noteFieldErrors.Add((
                    "Description",
                    $"Der må kun skrives en note til opgave {taskNote.TaskId} den {taskNote.Date:dd.MM.yyyy}, hvis der er registreret ekstraarbejde."));
            }

            if (noteFieldErrors.Count == 0)
            {
                continue;
            }

            if (!taskInfoCache.TryGetValue(taskNote.TaskId, out var taskInfo))
            {
                taskInfo = _taskRepo.GetByTaskId(taskNote.TaskId);
                taskInfoCache[taskNote.TaskId] = taskInfo;
            }

            foreach (var (memberName, rawMessage) in noteFieldErrors)
            {
                var key = $"TaskNotes[{taskNoteIndex}].{memberName}";
                var message = FormatTaskNoteValidationMessage(taskNote, taskInfo, rawMessage);
                errors.Add(new UgeseddelValidationError(key, message));

                if (summaryMessages.Add(message))
                {
                    errors.Add(new UgeseddelValidationError(string.Empty, message));
                }
            }
        }

        return preparedNotes;
    }

    // Formats validation messages for task notes to include task type, address, and task ID.
    private static string FormatTaskNoteValidationMessage(
        TaskNoteSubmission taskNote,
        VwTaskWithInfo? taskInfo,
        string? defaultMessage)
    {
        var taskType = taskInfo?.TaskType?.Trim();
        var address = taskInfo?.LocationAddress?.Trim();
        var taskDisplay = $"{(string.IsNullOrWhiteSpace(taskType) ? "Ukendt opgavetype" : taskType)} - {(string.IsNullOrWhiteSpace(address) ? "Ukendt adresse" : address)} OpgaveId: {taskNote.TaskId}";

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

    // Validates the collection of absence inputs, ensuring no duplicate dates,
    // all dates are within the selected week, Absence type rules hold, and no worked hours exist on the same date.
    private List<AbsenceSubmission> ValidateAbsenceCollection(
        int userId,
        IList<AbsenceSubmission> absences,
        IList<TimeEntrySubmission> entries,
        DateTime weekStart,
        DateTime weekEnd,
        List<UgeseddelValidationError> errors)
    {
        var seenAbsenceDates = new HashSet<DateTime>();
        var validAbsences = new List<AbsenceSubmission>();
        var hasShownAbsenceValidationSummaryError = false;

        for (var absenceIndex = 0; absenceIndex < absences.Count; absenceIndex++)
        {
            var absence = absences[absenceIndex];
            var absenceDateKey = $"Absences[{absenceIndex}].Date";

            if (!seenAbsenceDates.Add(absence.Date.Date))
            {
                errors.Add(new UgeseddelValidationError(
                    string.Empty,
                    "Ugesedlen indeholder et gentaget fravær."));
                continue;
            }

            if (absence.Date == default)
            {
                errors.Add(new UgeseddelValidationError(
                    absenceDateKey,
                    "En fraværsregistrering har en ugyldig dato."));

                if (!hasShownAbsenceValidationSummaryError)
                {
                    errors.Add(new UgeseddelValidationError(
                        string.Empty,
                        "En fraværsregistrering har en ugyldig dato."));
                    hasShownAbsenceValidationSummaryError = true;
                }

                continue;
            }

            if (!IsDateWithinWeek(absence.Date, weekStart, weekEnd))
            {
                errors.Add(new UgeseddelValidationError(
                    absenceDateKey,
                    "En fraværsdato ligger uden for den valgte uge."));

                if (!hasShownAbsenceValidationSummaryError)
                {
                    errors.Add(new UgeseddelValidationError(
                        string.Empty,
                        $"En fraværsdato ({absence.Date:dd.MM.yyyy}) ligger uden for den valgte uge ({weekStart:dd.MM.yyyy} - {weekEnd:dd.MM.yyyy})."));
                    hasShownAbsenceValidationSummaryError = true;
                }

                continue;
            }

            if (!string.IsNullOrWhiteSpace(absence.Type) && !Absence.IsValidType(absence.Type))
            {
                errors.Add(new UgeseddelValidationError(
                    $"Absences[{absenceIndex}].Type",
                    "Fraværstypen er ugyldig."));

                if (!hasShownAbsenceValidationSummaryError)
                {
                    errors.Add(new UgeseddelValidationError(
                        string.Empty,
                        "En eller flere fraværsregistreringer er ugyldige."));
                    hasShownAbsenceValidationSummaryError = true;
                }

                continue;
            }

            if (!string.IsNullOrWhiteSpace(absence.Type) && HasWorkedHoursOnDate(userId, absence.Date, entries))
            {
                errors.Add(new UgeseddelValidationError(
                    string.Empty,
                    "Der kan ikke registreres fravær på en dag med arbejdstimer."));
                continue;
            }

            validAbsences.Add(absence);
        }

        return validAbsences;
    }

    private bool HasWorkedHoursOnDate(int userId, DateTime date, IList<TimeEntrySubmission> entries)
    {
        var submittedEntriesForDate = entries
            .Where(entry => entry.Date.Date == date.Date)
            .ToList();

        if (submittedEntriesForDate.Count > 0)
        {
            return submittedEntriesForDate.Any(entry => entry.Hours > 0);
        }

        return _timeLogRepo
            .GetForUserAndDateRange(userId, date.Date, date.Date.AddDays(1))
            .Any(log => log.Hours > 0);
    }
}
