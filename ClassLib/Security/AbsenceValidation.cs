using System;

namespace ClassLib.Model;

// Partial class Absence - the generated Absence model may be regenerated from the database.
public partial class Absence
{
    public void Validate()
    {
        if (UserId <= 0)
            throw new ArgumentException("Bruger-ID skal være et positivt tal.", nameof(UserId));

        if (Date == default)
            throw new ArgumentException("Datoen skal udfyldes.", nameof(Date));

        if (!string.Equals(Discriminator, AbsenceTypes.Sickness, StringComparison.Ordinal) &&
            !string.Equals(Discriminator, AbsenceTypes.Vacation, StringComparison.Ordinal))
        {
            throw new ArgumentException("Fraværstypen er ugyldig.", nameof(Discriminator));
        }
    }
}
