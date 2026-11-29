using ClassLib.Model;
using ClassLib.Repo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace BorumProjektstyring.Pages
{
    public class CustomerPageModel : PageModel
    {
        private readonly CustomerRepo _customerRepo = new CustomerRepo();

        public List<Customer> Customers { get; private set; } = new List<Customer>();

        public bool ShowCreateModal { get; private set; }

        // ---=== Properties for create customer ===---

        // Customer Name
        [BindProperty]
        [Required(ErrorMessage = "Kundenavnet skal udfyldes.")]
        [StringLength(150, ErrorMessage = "Kundenavnet må ikke overskride 150 tegn.")]
        public string Name { get; set; } = string.Empty;

        // Contact Person
        [BindProperty]
        [Required(ErrorMessage = "Kontaktperson skal udfyldes.")]
        [StringLength(150, ErrorMessage = "Kontaktperson må ikke overskride 150 tegn.")]
        public string ContactPerson { get; set; } = string.Empty;

        // Email
        [BindProperty]
        [Required(ErrorMessage = "E-mail skal udfyldes.")]
        [EmailAddress(ErrorMessage = "E-mail er ikke gyldig. Prøv venligst igen.")]
        [StringLength(256, ErrorMessage = "E-mail må ikke overskride 256 tegn.")]
        public string Email { get; set; } = string.Empty;

        // Phone
        [BindProperty]
        [Required(ErrorMessage = "Telefon nr. skal udfyldes.")]
        [RegularExpression(@"^\+?[0-9 \-]{8,}$", ErrorMessage = "Telefon nr. må kun indeholde tal, mellemrum, + og - (mindst 8 tegn).")]
        [StringLength(20, ErrorMessage = "Telefon nr. må ikke overskride 20 tegn.")]
        public string Phone { get; set; } = string.Empty;

        // Website
        [BindProperty]
        [Required(ErrorMessage = "Hjemmeside skal udfyldes.")]
        [StringLength(255, ErrorMessage = "Hjemmeside må ikke overskride 255 tegn.")]
        public string Website { get; set; } = string.Empty;

        // Owner Id
        [BindProperty]
        [Range(1, int.MaxValue, ErrorMessage = "Ansvarlig-ID skal være et positivt tal.")]
        public int OwnerId { get; set; }

        public void OnGet(bool showCreateModal = false)
        {
            Customers = _customerRepo.GetAll();
            ShowCreateModal = showCreateModal; // true when URL has ?showCreateModal=true
        }

        // CreateCustomer()
        public IActionResult OnPostCreateCustomer()
        {
            // Check attributes ([Required]), ([ReqularExpression] etc..)
            if (!ModelState.IsValid)
            {
                return ShowFormAgain();
            }

            // Build customer from bound properties
            var newCustomer = new Customer
            {
                Name = Name,
                ContactPerson = ContactPerson,
                Email = Email,
                Phone = Phone,
                Website = Website,
                OwnerId = OwnerId
            };

            try
            {
                _customerRepo.Add(newCustomer);
                return RedirectToPage("/CustomerPage"); // Redirect after save means the page won't create the customer twice
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(ex.ParamName ?? string.Empty, ex.Message);
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "Ny kunde kunne ikke oprettes. Tjek at Ansvarlig-ID er korrekt."); //catch if Ansvarlig-ID doesn't exist
            }

            return ShowFormAgain();

        }

        // Reloads list and reopens the form with the error messages
        // Used when create customer fails and shows form again instead of user loosing everything
        private IActionResult ShowFormAgain()
        {
            Customers = _customerRepo.GetAll();
            ShowCreateModal = true;   // reopen the pop-up with the error
            return Page();
        }
    }
}
