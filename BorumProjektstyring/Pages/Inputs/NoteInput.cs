using System.ComponentModel.DataAnnotations;

namespace BorumProjektstyring.Pages.Inputs
{
    public class NoteInput
    {
        [Required(ErrorMessage = "Titel er påkrævet.")]
        [StringLength(20, ErrorMessage = "Titel skal være mellem 1 og 20 tegn.")]

        [StringLength(150, ErrorMessage = "Titlen må højst være 150 tegn.")]
        [Display(Name = "Titel")]
        public string Title { get; set; } = string.Empty;
            
        [Required(ErrorMessage = "Beskrivelse er påkrævet.")]
        [StringLength(250, ErrorMessage = "Beskrivelsen må ikke være længere end 250 tegn.")]
        [Display(Name = "Beskrivelse")]
        public string Description { get; set; } = string.Empty;

    }
}
