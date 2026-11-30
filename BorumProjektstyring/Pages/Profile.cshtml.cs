using BorumProjektstyring.Pages.Inputs;
using ClassLib.Interface;
using ClassLib.Model;
using ClassLib.Repo;
using ClassLib.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace BorumProjektstyring.Pages
{
    public class ProfileModel : PageModel
    {

        private readonly UserService _userService;
        private readonly IRepo<User> _userRepo;

        public ProfileModel(IUserAuthRepo repo)
        {
            _userService = new UserService(repo);
            _userRepo = new UserRepo();
        }

        [BindProperty]
        public ProfileInput Profile { get; set; } = new();

        [BindProperty]
        public PasswordInput Password { get; set; } = new();

        public string PasswordError { get; private set; }

        public string PasswordSuccess { get; private set; }

        public string UserSuccess { get; private set; }

        public bool PasswordDialogOpen { get; private set; }

        public int UserId { get; private set; }




        public IActionResult OnGet()
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out var userId))
            {
                return RedirectToPage("/Login");
            }

            var user = _userRepo.GetById(userId);

            if (user is null)
            {
                return NotFound();
            }

            Profile.Username = user.Name;
            Profile.Email = user.Email;
            Profile.Phone = user.Phone;
            UserId = userId;

            return Page();
        }

        public IActionResult OnPostPassword()
        {
            PasswordDialogOpen = true;

            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out var userId))
            {
                return RedirectToPage("/Login");
            }

            var user = _userRepo.GetById(userId);
            var email = user?.Email;

            if (string.IsNullOrWhiteSpace(email))
            {
                return RedirectToPage("/Login");
            }

            ModelState.Clear();
            if (!TryValidateModel(Password, nameof(Password)))
            {
                LoadProfileValues();
                return Page();
            }

            if (!_userService.AuthenticateUser(email, Password.CurrentPassword!))
            {
                PasswordError = "Den nuværende adgangskode er forkert.";
            }
            else if (!_userService.ChangePassword(
                email,
                Password.NewPassword!,
                out var passwordError))
            {
                PasswordError = passwordError;
            }
            else
            {
               
                PasswordSuccess = "Adgangskode er ændret.";
                PasswordDialogOpen = false;
                Password = new PasswordInput();
            }

            LoadProfileValues();
            return Page();
        }

        public IActionResult OnPostUser()
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdValue, out var userId))
            {
                return RedirectToPage("/Login");
            }
            var user = _userRepo.GetById(userId);
            if (user is null)
            {
                return NotFound();
            }

            ModelState.Clear();
            if (!TryValidateModel(Profile, nameof(Profile)))
            {
                return Page();
            }

            user.Name = Profile.Username!;
            user.Email = Profile.Email!;
            user.Phone = Profile.Phone!;

            _userRepo.Update(user, userId);
            UserSuccess = "Dine oplysninger er opdateret.";
            LoadProfileValues();
            return Page();
        }

        private void LoadProfileValues()
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out var userId))
            {
                return;
            }

            var user = _userRepo.GetById(userId);
            if (user is null)
            {
                return;
            }

            Profile.Username = user.Name;
            Profile.Email = user.Email;
            Profile.Phone = user.Phone;
        }






    }
}
