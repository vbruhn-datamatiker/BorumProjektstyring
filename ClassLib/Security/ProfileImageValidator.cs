using Microsoft.AspNetCore.Http;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;

namespace ClassLib.Security;

// This class represents the safe result of validation. The original upload
// stream is not returned because the image is decoded and written again below.
// Re-encoding gives the application a predictable JPEG output and removes
// unnecessary metadata and any content that is not part of the decoded image.
public sealed class ValidatedProfileImage : IDisposable
{
    public ValidatedProfileImage(Stream content)
    {
        Content = content;
    }

    // The stream is positioned at zero so it can immediately be copied to the
    // storage service.
    public Stream Content { get; }

    // Every accepted image is normalized to JPEG, regardless of its original
    // format. This keeps the image endpoint's response type predictable.
    public string Extension => ".jpg";

    // The normalized stream owns memory that must be released after the upload
    // handler has saved it. The handler uses a using declaration for this.
    public void Dispose() => Content.Dispose();
}

public sealed class ProfileImageValidator
{
    // Limiting the input before decoding protects the server from unnecessarily
    // large uploads and reduces memory/disk pressure.
    // max is 5mb
    public const long MaximumFileSize = 5 * 1024 * 1024;

    // Very large dimensions can consume significant resources when decoded,
    // even when the compressed file itself is relatively small.
    private const int MaximumDimension = 3000;

    // The extension is a first, user-friendly filter. It is not trusted as
    // proof that the uploaded content is actually an image.
    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };

    // The browser sends a content type with the file. It is useful as a second
    // filter, but it can also be falsified, so the file is decoded later.
    private static readonly HashSet<string> AllowedContentTypes =
        new(StringComparer.OrdinalIgnoreCase) { "image/jpeg", "image/png", "image/webp" };

    public async Task<ValidatedProfileImage?> ValidateAndNormalizeAsync(
        IFormFile? file,
        CancellationToken cancellationToken = default)
    {
        // A missing file, an empty file, and an oversized file are rejected
        // before any image-processing work starts.
        if (file is null || file.Length == 0 || file.Length > MaximumFileSize)
        {
            return null;
        }

        var extension = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(extension) ||
            !AllowedContentTypes.Contains(file.ContentType))
        {
            return null;
        }

        // ImageSharp reads the actual image structure. This means a text file
        // renamed to .jpg will fail instead of being stored as a photo.
        await using var uploadedContent = file.OpenReadStream();
        using var image = await Image.LoadAsync(uploadedContent, cancellationToken);

        if (image.Width > MaximumDimension || image.Height > MaximumDimension)
        {
            return null;
        }

        // Decode and re-encode instead of copying the original bytes. The
        // application stores one known format and avoids retaining arbitrary
        // uploaded metadata or content.
        var normalizedContent = new MemoryStream();
        await image.SaveAsJpegAsync(
            normalizedContent,
            new JpegEncoder { Quality = 85 },
            cancellationToken);
        normalizedContent.Position = 0;

        return new ValidatedProfileImage(normalizedContent);
    }
}
