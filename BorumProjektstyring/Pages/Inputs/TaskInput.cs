using System.ComponentModel.DataAnnotations;
using ClassLib.Model;

namespace BorumProjektstyring.Pages.Inputs
{
    public class TaskInput
    {
        public int TaskId { get; set; } 

        public int? NoteId { get; set; }

        public bool ShowUpdateTaskForm { get; set; }

        public bool ShowCreateNoteForm { get; set; }

        public bool ShowUpdateNoteForm { get; set; }

        public int LocationId { get; set; }

        public string StatusName { get; set; } = string.Empty;

        public string EndDate { get; set; } = string.Empty;

        public int ProjectId { get; set; }

        public int CreatorUserId { get; set; }

        public string CreatorName { get; set; } = string.Empty;

        public Project? TaskProject { get; set; }

        public List<Note> Notes { get; set; } = new();

        [Required(ErrorMessage = "Opgavens type skal udfyldes.")]
        [StringLength(100, ErrorMessage = "Opgavens beskrivelse må ikke overskride 100 tegn.")]
        [Display(Name = "Opgavetype/-beskrivelse")]
        public string Type { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Indtast et gyldigt afdelings-id.")]
        [Display(Name = "Afdelings-id")]
        public int DepartmentId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Vælg en status på opgaven.")]
        [Display(Name = "Status")]
        public int StatusId { get; set; }

        [Required(ErrorMessage = "Startdato skal udfyldes.")]
        [Display(Name = "Startdato")]
        [DataType(DataType.Date)]
        public DateTime? StartDate { get; set; }

        [Required(ErrorMessage = "Indtast en gyldig adresse.")]
        [RegularExpression(@"^\p{L}.*$", ErrorMessage = "Adressen skal begynde med et bogstav.")]
        [Display(Name = "Adresse")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "Indtast et postnummer.")]
        [RegularExpression(@"^[1-9][0-9]{3}$", ErrorMessage = "Postnummer skal bestå af præcis 4 tal og må ikke starte med 0.")]
        [Display(Name = "Postnummer")]
        public string PostalCode { get; set; } = string.Empty;

        public string? GoogleMapsUrl =>
            BuildGoogleMapsQuery() is { } query
                ? $"https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString(query)}"
                : null;

        public string? GoogleMapsEmbedUrl =>
            BuildGoogleMapsQuery() is { } query
                ? $"https://www.google.com/maps?q={Uri.EscapeDataString(query)}&hl=da&output=embed"
                : null;

        private string? BuildGoogleMapsQuery()
        {
            var parts = new string?[] { Address, PostalCode }
                .Where(part => !string.IsNullOrWhiteSpace(part))
                .Select(part => part!.Trim())
                .ToList();

            if (parts.Count == 0)
            {
                return null;
            }

            if (!parts.Any(part =>
                part.Contains("Danmark", StringComparison.OrdinalIgnoreCase) ||
                part.Contains("Denmark", StringComparison.OrdinalIgnoreCase)))
            {
                parts.Add("Danmark");
            }

            return string.Join(", ", parts);
        }
    }
}
