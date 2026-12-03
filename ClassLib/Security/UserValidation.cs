using System.Net.Mail;
using System.Text.RegularExpressions;

namespace ClassLib.Model;

public partial class User
{
    // UserValidation - same pattern as CustomerValidation

    // Roles
    public static readonly string[] AllowedRoles = { "Admin", "Koordinator", "Bruger" };

    /// <summary>Throws ArgumentException if a property is invalid.</summary>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Name))
            throw new ArgumentException("Navnet skal udfyldes.", nameof(Name));
        if (Name.Length > 150)
            throw new ArgumentException("Navnet må ikke overskride 150 tegn.", nameof(Name));
        if (!Regex.IsMatch(Name, @"^[\p{L} .'\-]+$"))
            throw new ArgumentException("Navnet må kun indeholde bogstaver, mellemrum, punktum, apostrof og bindestreg.", nameof(Name));

        if (string.IsNullOrWhiteSpace(Email))
            throw new ArgumentException("E-mail skal udfyldes.", nameof(Email));
        if (Email.Length > 256 || !MailAddress.TryCreate(Email, out _))
            throw new ArgumentException("E-mail er ikke gyldig.", nameof(Email));

        if (!string.IsNullOrWhiteSpace(Phone) && !Regex.IsMatch(Phone, @"^\+?[0-9 \-]{8,20}$"))
            throw new ArgumentException("Telefon nr. må kun indeholde tal, mellemrum, + og - (8-20 tegn).", nameof(Phone));
    }
}