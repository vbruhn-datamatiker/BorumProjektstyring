using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using ClassLib.Model;

namespace BorumProjektstyring.Pages.Inputs
{
    public class ProjektInput
    {
        // Properties for creating or editing a project
        [BindProperty]
        public int ProjectId { get; set; }

        // RegEX  Requires the first character to be any Unicode letter (supports accents and non-Latin scripts like é, å, ø, æ, ü, or Ñ
        [BindProperty]
        [Required(ErrorMessage = "Projektnavnet skal udfyldes.")]
        [StringLength(300, ErrorMessage = "Navnet må ikke fylde mere end 300 tegn.")]
        public string ProjectTitle { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Projekttype skal udfyldes.")]
        public string Type { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Startdato skal udfyldes.")]
        [DataType(DataType.Date)]
        public DateTime? StartDate { get; set; }

        [BindProperty]
        [Required(ErrorMessage ="Du kan ikke oprette et projekt uden at udfylde en beskrivelse")]
        [StringLength(1000, ErrorMessage = "Beskrivelsen kan maks fylde 1000 tegn.")]
        public string History { get; set; } = string.Empty;

        [BindProperty]
        [Range(1, int.MaxValue, ErrorMessage = "Projekt kan ikke oprettes uden en kunde tilvalgt.")]
        public int CustomerId { get; set; }

        [BindProperty]
        [Range(1, int.MaxValue, ErrorMessage = "Der skal tilvælges en ansvarlig på projektet.")]
        public int OwnerUserId { get; set; }

        [BindProperty]
        [Range(1, int.MaxValue, ErrorMessage = "Vælg en projektstatus.")]
        public int StatusId { get; set; }

        public List<Note> Notes { get; set; } = new();

        public string StatusName { get; set; } = string.Empty;
    }
}
