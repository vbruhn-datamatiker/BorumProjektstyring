using System;

namespace ClassLib.Model;

// Partial class Absence - the generated Absence model may be regenerated from the database.
public partial class Absence
{
    public static bool IsValidType(string? type) =>
        string.Equals(type, AbsenceTypes.Sickness, StringComparison.Ordinal) ||
        string.Equals(type, AbsenceTypes.Vacation, StringComparison.Ordinal);

    public void Validate()
    {
        if (UserId <= 0)
            throw new ArgumentException("Bruger-ID skal være et positivt tal.", nameof(UserId));

        if (Date == default)
            throw new ArgumentException("Datoen skal udfyldes.", nameof(Date));

        if (!IsValidType(Discriminator))
            throw new ArgumentException("Fraværstypen er ugyldig.", nameof(Discriminator));
    }
}
