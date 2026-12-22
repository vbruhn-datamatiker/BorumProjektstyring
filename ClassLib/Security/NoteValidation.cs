using System;

namespace ClassLib.Model;

public partial class Note
{
    public const string DailyExtraWorkTitle = "Ekstraarbejde";

    public void Validate()
    {
        if (OwnerUserId <= 0)
            throw new ArgumentException("Ejerens bruger-ID skal være et positivt tal.", nameof(OwnerUserId));

        if (string.IsNullOrWhiteSpace(Title))
            throw new ArgumentException("Notens titel skal udfyldes.", nameof(Title));

        if (Title.Length > 150)
            throw new ArgumentException("Notens titel må højst være 150 tegn.", nameof(Title));

        if (string.IsNullOrWhiteSpace(Description))
            throw new ArgumentException("Notens tekst skal udfyldes.", nameof(Description));
    }
}
