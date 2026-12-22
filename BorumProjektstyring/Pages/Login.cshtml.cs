using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ClassLib.Service;
using ClassLib.Interface;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace BorumProjektstyring.Pages
{
    [AllowAnonymous]
    public class LoginModel : PageModel
    {

        private readonly UserService _userService;
        private readonly IUserAuthRepo _userAuthRepo;

        public LoginModel(IUserAuthRepo repo)
        {
            _userAuthRepo = repo;
            _userService = new UserService(repo);
        }

        [BindProperty]
        public string Email { get; set; }

        [BindProperty]
        public string Password { get; set; }



        public void OnGet()
        {
        }


        public async Task<IActionResult> OnPostSubmit()
        {
            var userAuth = _userAuthRepo.GetAuthByEmail(Email);

            if (!ModelState.IsValid || !_userService.AuthenticateUser(Email, Password))
            {
                ModelState.AddModelError(string.Empty, "Ugyldigt brugernavn eller adgangskode.");
                return Page();
            }

            var role = userAuth?.Role;
            if (role != "Admin" && role != "Koordinator" && role != "Bruger")
            {
                ModelState.AddModelError(string.Empty, "Brugeren har ingen gyldig rolle.");
                return Page();
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, userAuth.UserId.ToString()),
                new(ClaimTypes.Name, userAuth.User.Name),
                new(ClaimTypes.Role, role),
                new("MustChangePassword", userAuth.MustChangePassword ? "true" : "false")
            };
            // Create a claims identity with the claims and the authentication scheme
            var claimsIdentity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme);

            // Sign in the user with the claims identity
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity));

            if (userAuth.MustChangePassword)
            {
                return RedirectToPage("/ChangePassword");
            }

            return role == "Admin"
                ? RedirectToPage("/Admin")
                : RedirectToPage("/Profile");
        }
    }
}
