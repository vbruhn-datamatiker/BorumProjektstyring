using BorumProjektstyring.Pages.Inputs;
using ClassLib.Interface;
using ClassLib.Model;
using ClassLib.Repo;
using ClassLib.Security;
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
        private readonly IUserRepo _userRepo;
        private readonly IProfileImageStorage _profileImageStorage;
        private readonly ProfileImageValidator _profileImageValidator;

        public ProfileModel(
            IUserAuthRepo repo,
            IUserRepo userRepo,
            IProfileImageStorage profileImageStorage,
            ProfileImageValidator profileImageValidator)
        {
            // These services are injected so the page model coordinates the
            // workflow without containing file-system or image-format logic.
            _userService = new UserService(repo);
            _userRepo = userRepo;
            _profileImageStorage = profileImageStorage;
            _profileImageValidator = profileImageValidator;
        }


        // Why new(); not new ProfileInput();? Because the compiler can infer the type from the property declaration. This is a feature of C# 9.0 called target-typed new expressions.
        // It allows you to use new() without specifying the type when the type can be inferred from the context.
        // In this case, the type of the Profile property is ProfileInput, so the compiler knows that new() should create a new instance of ProfileInput.
        [BindProperty]
        public ProfileInput Profile { get; set; } = new();

        [BindProperty]
        public PasswordInput Password { get; set; } = new();

        [BindProperty]
        public ProfilePhotoInput PhotoInput { get; set; } = new();

        public string PasswordError { get; private set; }

        public string PasswordSuccess { get; private set; }

        public string UserSuccess { get; private set; }

        public string PhotoError { get; private set; }

        public string PhotoSuccess { get; private set; }

        public string? CurrentPhotoUrl { get; private set; }

        public bool PasswordDialogOpen { get; private set; }

        public int UserId { get; private set; }




        public IActionResult OnGet()
        {
            
            // The user ID comes from the signed-in identity, not from a hidden
            // form field. This is the ownership check for the profile page.
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // We parse to int because the user ID is stored as an int in the database. If the user ID is not a valid int, we redirect to the login page.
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
            CurrentPhotoUrl = string.IsNullOrWhiteSpace(user.ImagePath)
                ? null
                // The browser receives a page URL, not a physical file path.
                // ProfileImage will authorize the request and stream the file.
                : "/ProfileImage";
            UserId = userId;

            return Page();
        }

        public async Task<IActionResult> OnPostPhotoAsync(CancellationToken cancellationToken)
        {
            // Razor Pages maps asp-page-handler="Photo" to this method. The
            // current user's claim determines which database row may change.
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

            // Validation also returns a normalized JPEG stream. The using
            // declaration ensures that temporary memory is released when the
            // request finishes, including when an error occurs.
            using var validatedImage = await _profileImageValidator
                .ValidateAndNormalizeAsync(PhotoInput.Photo, cancellationToken);

            if (validatedImage is null)
            {
                PhotoError = "Vælg et gyldigt JPG-, PNG- eller WebP-billede på højst 5 MB og 3000 x 3000 pixels.";
                LoadProfileValues();
                return Page();
            }

            string? newImagePath = null;
            try
            {
                // Save the new file before removing the old one. If saving
                // fails, the user's existing photo remains available.
                newImagePath = await _profileImageStorage.SaveAsync(
                    validatedImage.Content,
                    validatedImage.Extension,
                    cancellationToken);

                var previousImagePath = user.ImagePath;

                // Only ImagePath is changed here. The dedicated repository
                // method prevents this upload operation from updating name,
                // email, phone, or any other user property accidentally.
                if (_userRepo.UpdateImagePath(userId, newImagePath) is null)
                {
                    await _profileImageStorage.DeleteAsync(newImagePath, cancellationToken);
                    return NotFound();
                }

                // The database now points to the new file, so the old file can
                // be removed without risking a broken current reference.
                await _profileImageStorage.DeleteAsync(previousImagePath, cancellationToken);
                PhotoSuccess = "Profilbilledet er opdateret.";
            }
            catch (IOException)
            {
                // If the file was saved but a later operation failed, remove
                // the new orphan file. The old image is not removed until the
                // database update has succeeded.
                if (newImagePath is not null)
                {
                    await _profileImageStorage.DeleteAsync(newImagePath, cancellationToken);
                }

                PhotoError = "Profilbilledet kunne ikke gemmes. Prøv igen.";
            }

            LoadProfileValues();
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

            // Check if the current password is correct.
            // Could be done in the ChangePassword method, but this way we can give a more specific error message.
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
            // Clear the ModelState to ensure that the validation is performed on the updated Profile model.
            ModelState.Clear();
            if (!TryValidateModel(Profile, nameof(Profile)))
            {
                return Page();
            }

            // ! is for null-forgiving operator, it tells the compiler that we are sure that the value is not null, so it won't give a warning about possible null reference.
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
            // Every post handler returns the same Razor Page. Reloading values
            // ensures that the page still displays the current database state
            // after a photo, password, or personal-details operation.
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
            // The CurrentPhotoUrl property is set to null if the user has no profile image (i.e., ImagePath is null or whitespace). Otherwise, it is set to "/ProfileImage", which is a URL that the browser can use to request the profile image.
            CurrentPhotoUrl = string.IsNullOrWhiteSpace(user.ImagePath)
                ? null
                : "/ProfileImage";
        }






    }
}
