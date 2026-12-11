namespace Chassis.Files;

// The store of the files on a local folder, for development, where it is .data/files/ of the application, and
// the tests, where each instance has a folder of its own: each key is a file under the root, its segments as folders. An object is
// written to a temporary file first, then moved to its key, so that a reader never sees half an object, and a key already written is
// refused: an object is never rewritten. Never for production in a container, whose folder goes with each deployment.
public sealed class LocalFileStore : IFileStore
{
    private readonly string _root;

    // root: the folder of the store, created with the first object written, never before: an application whose container cannot write
    // there, such as one that runs as a user without rights on its folder, still starts, and only a write fails.
    public LocalFileStore(string root)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        _root = Path.GetFullPath(root);
    }

    // The folder of the store, absolute.
    public string Root => _root;

    public async Task WriteAsync(string key, Stream content, string contentType, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);
        var path = PathOf(key);
        if (File.Exists(path))
            throw new IOException($"The object '{key}' is already written: a store never rewrites an object.");

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + $".{Guid.NewGuid():N}.tmp";
        try
        {
            await using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81_920, useAsync: true))
                await content.CopyToAsync(file, cancellationToken);
            // Refused when another writer moved its object to the key in the meantime.
            File.Move(temporary, path, overwrite: false);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken)
    {
        var path = PathOf(key);
        try
        {
            return Task.FromResult<Stream?>(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 81_920, useAsync: true));
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return Task.FromResult<Stream?>(null);
        }
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        var path = PathOf(key);
        try
        {
            File.Delete(path);
        }
        catch (DirectoryNotFoundException)
        {
            // No folder, so no object.
        }
        return Task.CompletedTask;
    }

    private string PathOf(string key)
    {
        FileKeys.Check(key);
        return Path.Combine(_root, key.Replace('/', Path.DirectorySeparatorChar));
    }
}
