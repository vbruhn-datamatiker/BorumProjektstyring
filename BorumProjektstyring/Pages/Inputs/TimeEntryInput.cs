using ClassLib.Model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace BorumProjektstyring.Pages.Inputs;

public sealed class TimeEntryInput : IValidatableObject
{
    [BindProperty]
    [Range(1, int.MaxValue, ErrorMessage = "Opgaven er ugyldig.")]
    public int TaskId { get; set; }

    [BindProperty]
    public DateTime Date { get; set; }

    [BindProperty]
    public string Type { get; set; } = string.Empty;

    [BindProperty]
    public decimal Hours { get; set; }

    [BindNever]
    public DateTime WeekStart { get; set; }

    [BindNever]
    public DateTime WeekEnd { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Type is not TimeLog.RegularType and not TimeLog.ExtraType)
        {
            yield return new ValidationResult(
                "Tidsregistreringens type er ugyldig.",
                [nameof(Type)]);
        }

        if (Hours < 0 || Hours > 24)
        {
            yield return new ValidationResult(
                "Antallet af timer skal være mellem 0 og 24.",
                [nameof(Hours)]);
        }
    }
}
