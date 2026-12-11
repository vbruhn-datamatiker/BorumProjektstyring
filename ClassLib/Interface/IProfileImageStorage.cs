namespace ClassLib.Interface;

// The rest of the application should not need to know whether an image is
// stored on the local disk, in Azure Blob Storage, or somewhere else.
// This interface defines the small set of operations the profile feature needs.
public interface IProfileImageStorage
{
    // The caller supplies an already validated stream. The returned value is a
    // storage key, not an absolute Windows/Linux path. That key is what belongs
    // in Users.ImagePath.
    Task<string> SaveAsync(
        Stream source,
        string extension,
        CancellationToken cancellationToken = default);

    // Returns a readable stream for a previously stored key. A null result
    // means that the key is invalid or the file no longer exists.
    Task<Stream?> OpenReadAsync(
        string storedPath,
        CancellationToken cancellationToken = default);

    // Removes a previously stored image. The nullable argument allows this
    // method to be called when a user has never uploaded a photo.
    Task DeleteAsync(
        string? storedPath,
        CancellationToken cancellationToken = default);
}
