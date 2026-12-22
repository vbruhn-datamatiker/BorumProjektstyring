using BorumProjektstyring.Pages.Inputs;
using System.ComponentModel.DataAnnotations;
using Xunit;

namespace BorumProjektstyring.Tests;

public sealed class TaskNoteInputTests
{
    private static readonly DateTime WeekStart = new(2026, 12, 21);
    private static readonly DateTime WeekEnd = WeekStart.AddDays(6);

    [Fact]
    public void Validate_RequiresDescriptionWhenExtraHoursAreRegistered()
    {
        var input = ValidInput();
        input.ExtraHours = 2m;

        var results = Validate(input);

        Assert.Contains(results, result => result.ErrorMessage!.Contains("Skriv en note"));
    }

    [Fact]
    public void Validate_RejectsDescriptionWhenNoExtraHoursAreRegistered()
    {
        var input = ValidInput();
        input.Description = "Arbejde udført";

        var results = Validate(input);

        Assert.Contains(results, result => result.ErrorMessage!.Contains("Der må kun skrives en note"));
    }

    [Fact]
    public void Validate_AllowsEmptyDescriptionWithoutExtraHours()
    {
        var results = Validate(ValidInput());

        Assert.Empty(results);
    }

    [Fact]
    public void Validate_RejectsDateOutsideSelectedWeek()
    {
        var input = ValidInput();
        input.Date = WeekEnd.AddDays(1);

        var results = Validate(input);

        Assert.Contains(results, result => result.ErrorMessage!.Contains("uden for den valgte uge"));
    }

    private static List<ValidationResult> Validate(TaskNoteInput input)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(input, new ValidationContext(input), results, validateAllProperties: true);
        return results;
    }

    private static TaskNoteInput ValidInput() => new()
    {
        TaskId = 10,
        Date = WeekStart,
        WeekStart = WeekStart,
        WeekEnd = WeekEnd
    };
}
