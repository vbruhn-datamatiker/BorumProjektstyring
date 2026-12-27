using System;

namespace ClassLib.Model;

// Partial class TimeLog - if we re-scaffold from the database, TimeLog.cs gets overwritten.
public partial class TimeLog
{
    public const string RegularType = "Regular";
    public const string ExtraType = "Extra";
    public const decimal MinHours = 0m;
    public const decimal MaxHours = 24m;

    public static bool IsValidType(string? type) =>
        string.Equals(type, RegularType, StringComparison.Ordinal) ||
        string.Equals(type, ExtraType, StringComparison.Ordinal);

    public static bool IsValidHours(decimal hours) =>
        hours >= MinHours && hours <= MaxHours;

    /// <summary>Throws ArgumentException if a property is invalid.</summary>
    public void Validate()
    {
        if (UserId <= 0)
            throw new ArgumentException("Bruger-ID skal være et positivt tal.", nameof(UserId));

        if (TaskId <= 0)
            throw new ArgumentException("Opgave-ID skal være et positivt tal.", nameof(TaskId));

        if (Date == default)
            throw new ArgumentException("Datoen skal udfyldes.", nameof(Date));

        if (!IsValidHours(Hours))
            throw new ArgumentException("Antallet af timer skal være mellem 0 og 24.", nameof(Hours));

        if (!IsValidType(Type))
            throw new ArgumentException("Tidsregistreringens type er ugyldig.", nameof(Type));

        var expectedOvertime = string.Equals(Type, ExtraType, StringComparison.Ordinal);
        if (IsOverTime != expectedOvertime)
            throw new ArgumentException("Overarbejdsmarkeringen passer ikke til tidsregistreringens type.", nameof(IsOverTime));
    }
}
