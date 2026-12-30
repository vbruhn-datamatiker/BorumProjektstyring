using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace BorumProjektstyring.Pages;

public class AccessDeniedModel : PageModel
{
    public string? AttemptedPath { get; private set; }
    public string? AttemptedPageLabel { get; private set; }
    public string RequiredRoleLabel { get; private set; } = "Koordinator eller Admin";
    public string CurrentRole { get; private set; } = "Ukendt";
    public string PrimaryDestinationPage { get; private set; } = "/Ugeseddel";
    public string PrimaryDestinationLabel { get; private set; } = "Gå til min ugeseddel";

    public void OnGet(string? returnUrl = null)
    {
        // Return HTTP 403 Forbidden so browsers and diagnostics see the right status code.
        Response.StatusCode = StatusCodes.Status403Forbidden;

        CurrentRole = User.FindFirstValue(ClaimTypes.Role) ?? "Ukendt";

        if (User.IsInRole("Admin"))
        {
            PrimaryDestinationPage = "/Admin";
            PrimaryDestinationLabel = "Gå til brugeradministration";
        }
        else if (User.IsInRole("Koordinator"))
        {
            PrimaryDestinationPage = "/Kunder";
            PrimaryDestinationLabel = "Gå til kunder";
        }
        else
        {
            PrimaryDestinationPage = "/Ugeseddel";
            PrimaryDestinationLabel = "Gå til min ugeseddel";
        }

        // Only display local paths to avoid echoing untrusted external URLs.
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            var pathOnly = returnUrl.Split('?', '#')[0];
            AttemptedPath = pathOnly;

            if (pathOnly.Equals("/Admin", StringComparison.OrdinalIgnoreCase))
            {
                AttemptedPageLabel = "Brugeradministration";
                RequiredRoleLabel = "Admin";
            }
            else if (pathOnly.Equals("/Tidsregistreringer", StringComparison.OrdinalIgnoreCase))
            {
                AttemptedPageLabel = "Tidsregistreringer";
                RequiredRoleLabel = "Koordinator eller Admin";
            }
        }
    }
}

