using ClassLib.Model;
using ClassLib.Interface;
using ClassLib.Repo;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Globalization;   // add at the top, for the Danish sort (æ, ø, å)

namespace BorumProjektstyring.Pages
{
    public class KunderModel : PageModel
    {
        private readonly ICustomerRepo _customerRepo;

        public KunderModel(ICustomerRepo customerRepo)
        {
            _customerRepo = customerRepo;
        }

        // List for customers
        public List<Customer> Customers { get; private set; } = new List<Customer>();
        // List for inactive customers
        public List<Customer> InactiveCustomers { get; private set; } = new List<Customer>();

        // Bool for CreateCustomer Modal
        public bool ShowCreateModal { get; private set; }

        //Bool for UpdateCustomer Modal
        public bool ShowUpdateModal { get; private set; }
        // Bool for the archive section (inactive customers)
        public bool ShowArchive { get; private set; }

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

        // Id of the customer being update
        [BindProperty]
        public int UpdateId { get; set; }

        // Properties for filtering ans searching 
        public string Search { get; private set; } = string.Empty;
        public string? SearchMessage { get; private set; }
        public string SortDirection { get; private set; } = "asc";
        public string NextSortDirection => SortDirection == "asc" ? "desc" : "asc";


        // Property bools for admin rights (used in the cshtml to show/hide buttons)

        public bool ForAdmin => User.IsInRole("Admin");
        public bool ForProjectManager => User.IsInRole("ProjectManager");


        // OnGet
        public IActionResult OnGet(string? search, string? sortDirection, bool showCreateModal = false,
                  bool showUpdateModal = false, int updateId = 0, bool showArchive = false)
        {

            if (!ForAdmin && !ForProjectManager && (showCreateModal || showUpdateModal || updateId < 0))
            {
                return Forbid();
            }

            // Filter
            Search = search ?? string.Empty;
            SortDirection = sortDirection == "desc" ? "desc" : "asc";
            
            // Create customer modal
            ShowCreateModal = showCreateModal; // true when URL has ?showCreateModal=true
            // Update customer modal
            ShowUpdateModal = showUpdateModal || updateId > 0;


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

            // Update customer 
            if (updateId > 0)
            {
                var customerToEdit = _customerRepo.GetById(updateId);

                if (customerToEdit == null) 
                {
                    // Error message
                    SearchMessage = "Kunne ikke finde kunde, prøv venligst igen."; 
                } 
                else
                {
                    UpdateId = customerToEdit.CustomerId;
                    Name = customerToEdit.Name;
                    ContactPerson = customerToEdit.ContactPerson;
                    Email = customerToEdit.Email;
                    Phone = customerToEdit.Phone;
                    Website = customerToEdit.Website;
                    OwnerId = customerToEdit.OwnerId;
                }

            } 

            // Archive section - only load inactive customers when it's opened
            ShowArchive = showArchive;
            if (ShowArchive)
            {
                InactiveCustomers = _customerRepo.GetInactive();
            }


            return Page();
        }
    
        
        // CreateCustomer()
        public IActionResult OnPostCreateCustomer()
        {

            if (!User.IsInRole("Admin") && !User.IsInRole("ProjectManager"))
            {
                return Forbid(); // Return 403 Forbidden if user is not Admin or ProjectManager
            }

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

        // Like ShowFormAgain(), but reopens the edit section
        private IActionResult ShowUpdateFormAgain()
        {
            Customers = _customerRepo.GetAll().OrderBy(c => c.Name).ToList();
            ShowUpdateModal = true;
            return Page();
        }

        // UpdateCustomer()
        public IActionResult OnPostUpdateCustomer()
        {
            if (!User.IsInRole("Admin") && !User.IsInRole("ProjectManager"))
            {
                return Forbid(); // Return 403 Forbidden if user is not Admin or ProjectManager
            }

            if (!ModelState.IsValid)
            {
                return ShowUpdateFormAgain();
            }

            var customerToUpdate = _customerRepo.GetById(UpdateId);
            if (customerToUpdate == null)
            {
                return NotFound(); // Error 404 if customer does not exist
            }

            var updatedCustomer = new Customer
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
                _customerRepo.Update(updatedCustomer, UpdateId);
                return RedirectToPage("/Kunder");
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(ex.ParamName ?? string.Empty, ex.Message);
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "Kunden kunne ikke opdateres. Tjek at Ansvarlig-ID er korrekt.");
            }

            return ShowUpdateFormAgain();

        }

        // DeleteCustomer() - soft delete
        public IActionResult OnPostDeleteCustomer(int customerId)
        {
            if (!User.IsInRole("Admin") && !User.IsInRole("ProjectManager"))
            {
                return Forbid(); // Return 403 Forbidden if user is not Admin or ProjectManager
            }
            if (_customerRepo.SoftDelete(customerId) == null)
            {
                return NotFound(); // Fejlkode 404, hvis kunden ikke eksisterer
            }
            return RedirectToPage("/Kunder");
        }

        // RestoreCustomer() - undo soft delete
        public IActionResult OnPostRestoreCustomer(int customerId)
        {
            if (_customerRepo.Restore(customerId) == null)
            {
                return NotFound(); // Fejlkode 404, hvis kunden ikke eksisterer
            }
            return RedirectToPage("/Kunder", new { showArchive = true }); // stay in the archive
        }

    }
}
