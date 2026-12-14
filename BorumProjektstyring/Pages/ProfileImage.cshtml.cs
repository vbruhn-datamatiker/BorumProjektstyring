using ClassLib.Interface;
using ClassLib.Service;
using ClassLib.Repo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace BorumProjektstyring.Pages;

[Authorize]
public sealed class ProfileImageModel : PageModel
{
    private readonly IUserRepo _userRepo;
    private readonly IProfileImageStorage _profileImageStorage;

    public ProfileImageModel(IUserRepo userRepo, IProfileImageStorage profileImageStorage)
    {
        _userRepo = userRepo;
        _profileImageStorage = profileImageStorage;
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        // This endpoint is protected because the image files are outside
        // wwwroot and must not be public static assets. The identity claim also
        // means a caller cannot request another user's image by changing a URL
        // parameter.
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        var user = _userRepo.GetById(userId);
        if (user is null || string.IsNullOrWhiteSpace(user.ImagePath))
        {
            return NotFound();
        }

        // ImagePath is only a logical storage key. The storage service validates
        // it before turning it into a physical file path.
        var image = await _profileImageStorage.OpenReadAsync(
            user.ImagePath,
            cancellationToken);

        // The upload pipeline always creates JPEG files, so the response type
        // is fixed rather than inferred from an untrusted file name.
        // Do not let the browser keep an old photo after the user uploads a
        // replacement; the top-bar uses this same endpoint.
        Response.Headers.CacheControl = "no-store";

        return image is null
            ? NotFound()
            : File(image, "image/jpeg");
    }
}