using ClassLib.Interface;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;

namespace ClassLib.Service;

public sealed class ProfileImageStorageOptions
{
    // This path comes from appsettings.json. A relative path is resolved from
    // the application's content root, while an absolute path can be supplied
    // for a production server-specific storage location.
    public string RootPath { get; set; } = "App_Data/ProfileImages";
}

public sealed class LocalProfileImageStorage : IProfileImageStorage
{
    // ImagePath in the database uses this logical prefix. It deliberately does
    // not expose the physical location of the application's files.
    private const string StoredPathPrefix = "profile-images/";
    private readonly string _rootPath;

    public LocalProfileImageStorage(
        IWebHostEnvironment environment,
        IOptions<ProfileImageStorageOptions> options)
    {
        // Path.IsPathRooted lets us support both of these configurations:
        //   App_Data/ProfileImages       (relative to the application)
        //   D:\BorumData\ProfileImages    (absolute server path)
        if (Path.IsPathRooted(options.Value.RootPath))
        {
            _rootPath = Path.GetFullPath(options.Value.RootPath);
        }
        else
        {
            _rootPath = Path.GetFullPath(
                Path.Combine(environment.ContentRootPath, options.Value.RootPath));
        }

        // The folder may not exist on a new developer machine or after a fresh
        // deployment, so create it before the first upload is attempted.
        Directory.CreateDirectory(_rootPath);
    }

    public async Task<string> SaveAsync(
        Stream source,
        string extension,
        CancellationToken cancellationToken = default)
    {
        // The validator currently normalizes every accepted image to JPEG. We
        // still normalize the extension here so the storage service remains
        // safe if another caller uses it in the future.
        var normalizedExtension = extension.ToLowerInvariant();

        // Never use the original upload name. It may contain unsafe characters,
        // may collide with another user's file, and is controlled by the client.
        var fileName = $"{Guid.NewGuid():N}{normalizedExtension}";
        var fullPath = Path.Combine(_rootPath, fileName);

        // CreateNew fails instead of overwriting an existing file. A GUID makes
        // collisions extremely unlikely, and this is an additional safeguard.
        await using var target = new FileStream(
            fullPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 64 * 1024,
            useAsync: true);

        await source.CopyToAsync(target, cancellationToken);

        // Store a portable logical key in the database. Do not store fullPath:
        // absolute paths are machine-specific and reveal server information.
        return $"{StoredPathPrefix}{fileName}";
    }

    public Task<Stream?> OpenReadAsync(
        string storedPath,
        CancellationToken cancellationToken = default)
    {
        // Always validate a database key before combining it with the storage
        // root. This protects the file system even if the database contains a
        // bad value or someone manages to tamper with a stored key.
        var fullPath = GetSafeFullPath(storedPath);
        if (fullPath is null || !File.Exists(fullPath))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(
            fullPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 64 * 1024,
            useAsync: true);

        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteAsync(
        string? storedPath,
        CancellationToken cancellationToken = default)
    {
        // Deletion uses the same safety checks as reading. In particular, a
        // user-provided value must never be able to delete an arbitrary file.
        var fullPath = GetSafeFullPath(storedPath);
        if (fullPath is not null && File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    private string? GetSafeFullPath(string? storedPath)
    {
        // Only keys created by this storage service are accepted. A key such as
        // "C:\\Windows\\..." or "../some-file" is rejected immediately.
        if (string.IsNullOrWhiteSpace(storedPath) ||
            !storedPath.StartsWith(StoredPathPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var fileName = storedPath[StoredPathPrefix.Length..];
        if (string.IsNullOrWhiteSpace(fileName) ||
            fileName.Contains(Path.DirectorySeparatorChar) ||
            fileName.Contains(Path.AltDirectorySeparatorChar) ||
            fileName.Contains("..", StringComparison.Ordinal))
        {
            return null;
        }

        // GetFullPath normalizes the result. The final StartsWith check makes
        // sure the normalized path is still inside _rootPath.
        var fullPath = Path.GetFullPath(Path.Combine(_rootPath, fileName));
        return fullPath.StartsWith(
            _rootPath + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase)
            ? fullPath
            : null;
    }
}
