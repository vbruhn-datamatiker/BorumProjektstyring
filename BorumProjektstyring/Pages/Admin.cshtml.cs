using ClassLib.Model;
using ClassLib.Repo;
using ClassLib.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BorumProjektstyring.Pages
{
    [Authorize(Roles = "Admin")]
    public class AdminModel : PageModel
    {
        private readonly AdminService _adminService;
        private readonly UserRepo _userRepo;

        public AdminModel(AdminService adminService, UserRepo userRepo)
        {
            _adminService = adminService;
            _userRepo = userRepo;
        }

        public List<User> Users { get; private set; } = new List<User>();
        public bool ShowCreateSection { get; private set; }
        public bool ShowUpdateSection { get; private set; }
        public string? Message { get; private set; }

        // Shared by create and update (like Kunder)
        // Insert Required
        [BindProperty] public int UpdateId { get; set; }
        [BindProperty] public string Name { get; set; } = string.Empty;
        [BindProperty] public string Email { get; set; } = string.Empty;
        [BindProperty] public string? Phone { get; set; }
        [BindProperty] public string Role { get; set; } = "Bruger";
        [BindProperty] public string? TempPassword { get; set; }   // never shown, only set

        public void OnGet(bool showCreateSection = false, int updateId = 0)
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
        }

        // CreateUser()
        public IActionResult OnPostCreateUser()
        {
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
        //public IActionResult OnPostDeactivateUser(int userId)
        //{
        //    // An admin must not deactivate themselves
        //    if (User.FindFirstValue(ClaimTypes.NameIdentifier) == userId.ToString())
        //    {
        //        Message = "Du kan ikke deaktivere dig selv.";
        //        Users = _userRepo.GetAllWithAuth();
        //        return Page();
        //    }

        //    if (!_adminService.DeactivateUser(userId))
        //    {
        //        return NotFound(); // Fejlkode 404, hvis brugeren ikke eksisterer
        //    }
        //    return RedirectToPage("/Admin");
        //}

        //// RestoreUser()
        //public IActionResult OnPostRestoreUser(int userId)
        //{
        //    if (!_adminService.RestoreUser(userId))
        //    {
        //        return NotFound();
        //    }
        //    return RedirectToPage("/Admin");
        //}


        private IActionResult ShowAgain(bool create)
        {
            Users = _userRepo.GetAllWithAuth();
            ShowCreateSection = create;
            ShowUpdateSection = !create;
            return Page();
        }
    }
}