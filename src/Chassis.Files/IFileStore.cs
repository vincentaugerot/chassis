namespace Chassis.Files;

// The store of the files of an application: objects of bytes, each under its key, such as
// fleet/2026/12/0193a6c2-....jpg, which the application writes once and never rewrites: a new version is a new object under a new key.
// What the bytes are, their type, their size and who may read them, the application keeps in its database. Adapters: a local folder,
// LocalFileStore, and an S3 bucket, S3FileStore of Chassis.Files.S3.
public interface IFileStore
{
    // Writes the object of the key, from the start of content to its end. A key already written is refused by the local folder and
    // replaced by an S3 bucket, which does not check: the application gives each object a key of its own, such as its identifier.
    Task WriteAsync(string key, Stream content, string contentType, CancellationToken cancellationToken);

    // The content of the object of the key, to read once and dispose of, or null when no object has that key.
    Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken);

    // Deletes the object of the key. Nothing happens for a key without object: deleting twice is harmless.
    Task DeleteAsync(string key, CancellationToken cancellationToken);
}
