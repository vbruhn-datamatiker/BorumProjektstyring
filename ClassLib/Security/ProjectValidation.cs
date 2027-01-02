using System;

namespace ClassLib.Model;

// ProjectValidation is kept in the Security folder, following the same partial-class pattern as the other models.
public partial class Project
{
    /// <summary>Throws ArgumentException if a project property is invalid.</summary>
    public void Validate()
    {
        // Project title is required and must match the limit used by ProjektInput.
        if (string.IsNullOrWhiteSpace(ProjectTitle))
            throw new ArgumentException("Projektnavnet skal udfyldes.", nameof(ProjectTitle));
        if (ProjectTitle.Length > 300)
            throw new ArgumentException("Navnet må ikke fylde mere end 300 tegn.", nameof(ProjectTitle));

        // Project type is required before a project can be saved.
        if (string.IsNullOrWhiteSpace(Type))
            throw new ArgumentException("Projekttype skal udfyldes.", nameof(Type));
        if (Type.Length > 100)
            throw new ArgumentException("Projekttype må ikke fylde mere end 100 tegn.", nameof(Type));

        // A project description is required and is limited to 1000 characters.
        if (string.IsNullOrWhiteSpace(History))
            throw new ArgumentException("Du kan ikke oprette et projekt uden at udfylde en beskrivelse", nameof(History));
        if (History.Length > 1000)
            throw new ArgumentException("Beskrivelsen kan maks fylde 1000 tegn.", nameof(History));

        // The start date must be supplied; default(DateTime) means no usable date was chosen.
        if (StartDate == default)
            throw new ArgumentException("Startdato skal udfyldes.", nameof(StartDate));

        // Foreign-key fields must point to valid existing records.
        if (CustomerId <= 0)
            throw new ArgumentException("Projekt kan ikke oprettes uden en kunde tilvalgt.", nameof(CustomerId));
        if (OwnerUserId <= 0)
            throw new ArgumentException("Der skal tilvælges en ansvarlig på projektet.", nameof(OwnerUserId));
        if (StatusId <= 0)
            throw new ArgumentException("Vælg en projektstatus.", nameof(StatusId));
    }
}
