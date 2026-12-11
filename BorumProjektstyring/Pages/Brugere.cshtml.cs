using ClassLib.Model;
using ClassLib.Repo;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Globalization;   // add at the top, for the Danish sort (æ, ø, å)

namespace BorumProjektstyring.Pages
{
    public class BrugereModel : PageModel
    {
        private readonly UserRepo _userRepo;

        // List for customers
        public List<User> Users { get; private set; } = new List<User>();

        // Properties for filtering ans searching 
        public string Search { get; private set; } = string.Empty;
        public string? SearchMessage { get; private set; }
        public string SortDirection { get; private set; } = "asc";
        public string NextSortDirection => SortDirection == "asc" ? "desc" : "asc";

        // The user whose details are shown (null = section hidden)
        public User? SelectedUser { get; private set; }


        public BrugereModel(UserRepo userRepo)
        {
            _userRepo = userRepo; // injected, registered in Program.cs (AddScoped<UserRepo>)
        }

        // OnGet
        public void OnGet(string? search, string? sortDirection, int detailsId = 0)
        {
            // Filter
            Search = search ?? string.Empty;
            SortDirection = sortDirection == "desc" ? "desc" : "asc";

            // Loads users with their role, also filters out inactive users
            var users = _userRepo.GetAllWithAuth().AsEnumerable();

            //Search options: user name or email (ignores upper/lower case)
            if (!string.IsNullOrWhiteSpace(Search))
            {
                users = users.Where(c =>
                    // Customer name
                    (c.Name ?? "").Contains(Search, StringComparison.OrdinalIgnoreCase) ||
                    // Contact person
                    // Email
                    (c.Email ?? "").Contains(Search, StringComparison.OrdinalIgnoreCase));

                // Search gave no results
                if (!users.Any())
                {
                    SearchMessage = $"Kunne ikke finde bruger. Prøv igen. \"{Search}\".";
                }

            }

            // Sort by name A-Å or Å-A
            var danish = StringComparer.Create(CultureInfo.GetCultureInfo("da-DK"), ignoreCase: true);
            Users = (SortDirection == "asc"
                    ? users.OrderBy(c => c.Name, danish)
                    : users.OrderByDescending(c => c.Name, danish))
                .ToList();


            // Details section - only when a user is clicked (?detailsId=...)
            if (detailsId > 0)
            {
                SelectedUser = Users.FirstOrDefault(u => u.UserId == detailsId);
                if (SelectedUser == null)
                {
                    SearchMessage = "Kunne ikke finde brugeren.";
                }
            }
        }

    }
}
