using System;

namespace ClassLib.Model;

public partial class Note
{
    public const string DailyExtraWorkTitle = "Ekstraarbejde";
    public const int MaxTitleLength = 150;
    public const int MaxDailyExtraWorkDescriptionLength = 2000;

    public static bool IsValidDailyExtraWorkDescriptionLength(string? description) =>
        description is null || description.Length <= MaxDailyExtraWorkDescriptionLength;

    public static bool RequiresDescriptionForExtraWork(decimal extraHours, string? description) =>
        extraHours > 0 && string.IsNullOrWhiteSpace(description);

    public static bool HasDescriptionWithoutExtraWork(decimal extraHours, string? description) =>
        extraHours <= 0 && !string.IsNullOrWhiteSpace(description);

    public void Validate()
    {
        if (OwnerUserId <= 0)
            throw new ArgumentException("Ejerens bruger-ID skal være et positivt tal.", nameof(OwnerUserId));

        if (string.IsNullOrWhiteSpace(Title))
            throw new ArgumentException("Notens titel skal udfyldes.", nameof(Title));

        if (Title.Length > MaxTitleLength)
            throw new ArgumentException("Notens titel må højst være 150 tegn.", nameof(Title));

        if (string.IsNullOrWhiteSpace(Description))
            throw new ArgumentException("Notens tekst skal udfyldes.", nameof(Description));
    }
}
