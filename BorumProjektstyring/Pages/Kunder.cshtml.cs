using ClassLib.Model;
using ClassLib.Repo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Globalization;   // add at the top, for the Danish sort (æ, ø, å)

namespace BorumProjektstyring.Pages
{
    public class KunderModel : PageModel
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

        // Properties for filtering ans searching 
        public string Search { get; private set; } = string.Empty;
        public string? SearchMessage { get; private set; }
        public string SortDirection { get; private set; } = "asc";
        public string NextSortDirection => SortDirection == "asc" ? "desc" : "asc";


        // OnGet
        public void OnGet(string? search, string? sortDirection, bool showCreateModal = false)
        {
            // Filter
            Search = search ?? string.Empty;
            SortDirection = sortDirection == "desc" ? "desc" : "asc";
            
            ShowCreateModal = showCreateModal; // true when URL has ?showCreateModal=true

            // Replaced Customers = _customerRepo.GetAll() 
            var customers = _customerRepo.GetAll().AsEnumerable();

            //Search options: Customer name, contact person or email (ignores upper/lower case)
            if (!string.IsNullOrWhiteSpace(Search))
            {
                customers = customers.Where(c =>
                    // Customer name
                    (c.Name ?? "").Contains(Search, StringComparison.OrdinalIgnoreCase) ||
                    // Contact person
                    (c.ContactPerson ?? "").Contains(Search, StringComparison.OrdinalIgnoreCase) ||
                    // Email
                    (c.Email ?? "").Contains(Search, StringComparison.OrdinalIgnoreCase));

                // Search gave no results
                if (!customers.Any())
                {
                    SearchMessage = $"Kunne ikke finde kunde, kontaktperson eller email. Prøv igen. \"{Search}\".";
                }

            }

            // Sort by name A-Å or Å-A
            var danish = StringComparer.Create(CultureInfo.GetCultureInfo("da-DK"), ignoreCase: true);
            Customers = (SortDirection == "asc"
                    ? customers.OrderBy(c => c.Name, danish)
                    : customers.OrderByDescending(c => c.Name, danish))
                .ToList();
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
                return RedirectToPage("/Kunder"); // Redirect after save means the page won't create the customer twice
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
            // Updated with OrderBy() so the list is sorted after a validation error
            Customers = _customerRepo.GetAll().OrderBy(c => c.Name).ToList();
            ShowCreateModal = true;   // reopen the pop-up with the error
            return Page();
        }
    }
}
