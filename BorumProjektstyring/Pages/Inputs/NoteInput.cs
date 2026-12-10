using System.ComponentModel.DataAnnotations;

namespace BorumProjektstyring.Pages.Inputs
{
    public class NoteInput
    {
        [Required(ErrorMessage = "Titel er påkrævet.")]
        [StringLength(20, ErrorMessage = "Titel skal være mellem 1 og 20 tegn.")]

        public string Title { get; set; }
            
        [Required(ErrorMessage = "Beskrivelse er påkrævet.")]
        [StringLength(250, ErrorMessage = "Beskrivelsen må ikke være længere end 250 tegn.")]
        public string Description { get; set; }

    }
}
