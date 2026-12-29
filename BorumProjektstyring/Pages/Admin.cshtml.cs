using ClassLib.Model;
using ClassLib.Interface;
using ClassLib.Repo;
using ClassLib.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace BorumProjektstyring.Pages
{
    [Authorize(Roles = "Admin")]
    public class AdminModel : PageModel
    {
        private readonly AdminService _adminService;
        private readonly IUserRepo _userRepo;

        public AdminModel(AdminService adminService, IUserRepo userRepo)
        {
            _adminService = adminService;
            _userRepo = userRepo;
        }

        // List for all active users
        public List<User> Users { get; private set; } = new List<User>();
        // List for inactive users
        public List<User> InactiveUsers { get; private set; } = new List<User>();
        public bool ShowCreateSection { get; private set; }
        public bool ShowUpdateSection { get; private set; }
        public string? Message { get; private set; }
        // Bool for archive section (inactive users)
        public bool ShowArchive { get; private set; }


        // ---=== Properties for Admin (shared by create and update) ===---

        // Id of the user being updated
        [BindProperty]
        public int UpdateId { get; set; }

        // Name
        [BindProperty]
        [Required(ErrorMessage = "Navnet skal udfyldes.")]
        [StringLength(150, ErrorMessage = "Navnet må ikke overskride 150 tegn.")]
        [RegularExpression(@"^[\p{L} .'\-]+$", ErrorMessage = "Navnet må kun indeholde bogstaver, mellemrum, punktum, apostrof og bindestreg.")]
        public string Name { get; set; } = string.Empty;

        // Email
        [BindProperty]
        [Required(ErrorMessage = "E-mail skal udfyldes.")]
        [EmailAddress(ErrorMessage = "E-mail er ikke gyldig. Prøv venligst igen.")]
        [StringLength(256, ErrorMessage = "E-mail må ikke overskride 256 tegn.")]
        public string Email { get; set; } = string.Empty;

        // Phone (not required for users (unlike Kunder))
        [BindProperty]
        [RegularExpression(@"^\+?[0-9 \-]{8,20}$", ErrorMessage = "Telefon nr. må kun indeholde tal, mellemrum, + og - (8-20 tegn).")]
        public string? Phone { get; set; }

        // Role (must be one of User.AllowedRoles)
        [BindProperty]
        [Required(ErrorMessage = "Rolle skal vælges.")]
        [RegularExpression("^(Admin|Koordinator|Bruger)$", ErrorMessage = "Ugyldig rolle.")]
        public string Role { get; set; } = "Bruger";

        // Temporary password, never shown, only set.
        // Not [Required], because it may be empty on update (= keep the current password).
        // The full password rules are checked in PasswordPolicy (AdminService).
        [BindProperty]
        [StringLength(128, ErrorMessage = "Adgangskoden må højst være 128 tegn.")]
        public string? TempPassword { get; set; }

        public void OnGet(bool showCreateSection = false, int updateId = 0, bool showArchive = false)
        {
            Users = _userRepo.GetAllWithAuth();
            ShowCreateSection = showCreateSection;
            ShowUpdateSection = updateId > 0;

            if (updateId > 0)
            {
                var userToUpdate = Users.FirstOrDefault(u => u.UserId == updateId);
                if (userToUpdate == null)
                {
                    Message = "Kunne ikke finde brugeren.";
                }
                else
                {
                    UpdateId = userToUpdate.UserId;
                    Name = userToUpdate.Name;
                    Email = userToUpdate.Email;
                    Phone = userToUpdate.Phone;
                    Role = userToUpdate.UserAuthentication?.Role ?? "Bruger";
                }
            }

            // Archive section - only load inactive users when it's opened
            ShowArchive = showArchive;
            if (ShowArchive)
            {
                InactiveUsers = _userRepo.GetInactiveWithAuth();
            }

        }

        // CreateUser()
        public IActionResult OnPostCreateUser()
        {
            // Checks attributes ([Required], [StringLength] etc.)
            if (!ModelState.IsValid)
            {
                return ShowAgain(create: true); // show the form again with the error messages
            }

            try
            {
                var newUser = new User { Name = Name, Email = Email, Phone = Phone };
                _adminService.CreateUser(newUser, Role, TempPassword ?? string.Empty);
                return RedirectToPage("/Admin");
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(ex.ParamName ?? string.Empty, ex.Message);
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "Brugeren kunne ikke oprettes. Er e-mailen allerede i brug?");
            }
            return ShowAgain(create: true);
        }

        // UpdateUser() - and reset password if a new one is typed
        public IActionResult OnPostUpdateUser()
        {
            // Makes Admin unable to remove their own admin role (to avoid having no admins in the system)
            if (User.FindFirstValue(ClaimTypes.NameIdentifier) == UpdateId.ToString() && Role != "Admin")
            {
                ModelState.AddModelError("Role", "Du kan ikke fjerne din egen admin-rolle.");
                return ShowAgain(create: false);
            }

            // Check the attributes ([Required], [StringLength] ...) before saving anything
            if (!ModelState.IsValid)
            {
                return ShowAgain(create: false); // show the edit form again with the errors
            }

            try
            {
                var changes = new User { Name = Name, Email = Email, Phone = Phone };
                if (_adminService.UpdateUser(UpdateId, changes, Role) == null)
                {
                    return NotFound(); // Fejlkode 404, hvis brugeren ikke eksisterer
                }

                if (!string.IsNullOrWhiteSpace(TempPassword))
                {
                    _adminService.ResetPassword(UpdateId, TempPassword);
                }
                return RedirectToPage("/Admin");
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(ex.ParamName ?? string.Empty, ex.Message);
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "Brugeren kunne ikke opdateres. Er e-mailen allerede i brug?");
            }
            return ShowAgain(create: false);
        }

        // DeleteUser()
        public IActionResult OnPostDeleteUser(int userId)
        {
            // An admin must not delete themselves
            var myId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (myId == userId.ToString())
            {
                Message = "Du kan ikke slette dig selv.";
                Users = _userRepo.GetAllWithAuth();
                return Page();
            }

            try
            {
                if (!_adminService.DeleteUser(userId))
                {
                    return NotFound();
                }
            }

            catch (DbUpdateException)
            {
                Message = "Brugeren kan ikke slettes, fordi den har tilknyttede kunder, projekter eller opgaver.";
                Users = _userRepo.GetAllWithAuth();
                return Page();
            }
            return RedirectToPage("/Admin");
        }

        //// DeactivateUser() - soft delete
        public IActionResult OnPostDeactivateUser(int userId)
        {
            // An admin must not deactivate themselves
            if (User.FindFirstValue(ClaimTypes.NameIdentifier) == userId.ToString())
            {
                Message = "Du kan ikke deaktivere dig selv.";
                Users = _userRepo.GetAllWithAuth();
                return Page();
            }

            if (!_adminService.DeactivateUser(userId))
            {
                return NotFound(); // Fejlkode 404, hvis brugeren ikke eksisterer
            }
            return RedirectToPage("/Admin");
        }

        // RestoreUser()
        public IActionResult OnPostRestoreUser(int userId)
        {
            if (!_adminService.RestoreUser(userId))
            {
                return NotFound();
            }
            return RedirectToPage("/Admin", new { showArchive = true });
        }


        // Returns page with return Page();
        // A redirect would start a new request and ModelState and typed values would be lost
        private IActionResult ShowAgain(bool create)
        {
            Users = _userRepo.GetAllWithAuth();
            ShowCreateSection = create;
            ShowUpdateSection = !create;
            return Page();
        }
    }
}