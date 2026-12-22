using ClassLib.Model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace BorumProjektstyring.Pages.Inputs;

public sealed class AbsenceInput : IValidatableObject
{
    [BindProperty]
    public DateTime Date { get; set; }

    [BindProperty]
    public string? Type { get; set; }

    [BindProperty]
    public string? Description { get; set; }

    [BindNever]
    public DateTime WeekStart { get; set; }

    [BindNever]
    public DateTime WeekEnd { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Type) &&
            Type is not AbsenceTypes.Sickness and not AbsenceTypes.Vacation)
        {
            yield return new ValidationResult(
                "Fraværstypen er ugyldig.",
                [nameof(Type)]);
        }
    }
}
