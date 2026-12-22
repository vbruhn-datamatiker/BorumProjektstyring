using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace BorumProjektstyring.Pages.Inputs;

public sealed class TaskNoteInput : IValidatableObject
{
    [BindProperty]
    [Range(1, int.MaxValue, ErrorMessage = "Opgaven er ugyldig.")]
    public int TaskId { get; set; }

    [BindProperty]
    public DateTime Date { get; set; }

    [BindProperty]
    [StringLength(2000, ErrorMessage = "Noten må højst fylde 2000 tegn.")]
    public string? Description { get; set; }

    [BindNever]
    public decimal ExtraHours { get; set; }

    [BindNever]
    public DateTime WeekStart { get; set; }

    [BindNever]
    public DateTime WeekEnd { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ExtraHours > 0 && string.IsNullOrWhiteSpace(Description))
        {
            yield return new ValidationResult(
                $"Skriv en note til ekstraarbejdet på opgave {TaskId} den {Date:dd.MM.yyyy}.",
                [nameof(Description)]);
        }
    }
}
