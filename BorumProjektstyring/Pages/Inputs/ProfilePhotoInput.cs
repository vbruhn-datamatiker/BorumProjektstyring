using Microsoft.AspNetCore.Http;

namespace BorumProjektstyring.Pages.Inputs;

public sealed class ProfilePhotoInput
{
    // IFormFile represents the multipart/form-data file sent by the browser.
    // It is deliberately separate from ProfileInput because a photo upload has
    // different validation and processing rules than name/email/phone fields.
    public IFormFile? Photo { get; set; }
}