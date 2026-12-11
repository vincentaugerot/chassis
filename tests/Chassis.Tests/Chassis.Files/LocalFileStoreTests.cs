using System.Text;
using Chassis.Files;

namespace Chassis.Files.Tests;

public sealed class LocalFileStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"chassis-files-{Guid.NewGuid():N}");

    private CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Writes_an_object_under_its_key_then_reads_it_back()
    {
        var store = new LocalFileStore(_root);

        await store.WriteAsync("fleet/2026/12/a.jpg", Content("une photo"), "image/jpeg", Token);

        File.Exists(Path.Combine(_root, "fleet", "2026", "12", "a.jpg")).ShouldBeTrue();
        (await ReadAsync(store, "fleet/2026/12/a.jpg")).ShouldBe("une photo");
        Directory.GetFiles(_root, "*.tmp", SearchOption.AllDirectories).ShouldBeEmpty();
    }

    [Fact]
    public async Task Never_rewrites_an_object()
    {
        var store = new LocalFileStore(_root);
        await store.WriteAsync("fleet/a.jpg", Content("la première"), "image/jpeg", Token);

        await Should.ThrowAsync<IOException>(() => store.WriteAsync("fleet/a.jpg", Content("la seconde"), "image/jpeg", Token));

        (await ReadAsync(store, "fleet/a.jpg")).ShouldBe("la première");
        Directory.GetFiles(_root, "*.tmp", SearchOption.AllDirectories).ShouldBeEmpty();
    }

    [Fact]
    public async Task Reads_null_for_a_key_without_object()
    {
        var store = new LocalFileStore(_root);

        (await store.OpenReadAsync("fleet/missing.jpg", Token)).ShouldBeNull();
        (await store.OpenReadAsync("nowhere/at/all.jpg", Token)).ShouldBeNull();
    }

    [Fact]
    public async Task Deletes_an_object_and_deleting_it_again_is_harmless()
    {
        var store = new LocalFileStore(_root);
        await store.WriteAsync("fleet/a.jpg", Content("x"), "image/jpeg", Token);

        await store.DeleteAsync("fleet/a.jpg", Token);
        await store.DeleteAsync("fleet/a.jpg", Token);
        await store.DeleteAsync("nowhere/at/all.jpg", Token);

        (await store.OpenReadAsync("fleet/a.jpg", Token)).ShouldBeNull();
    }

    [Fact]
    public async Task Refuses_a_key_that_would_leave_its_folder()
    {
        var store = new LocalFileStore(_root);

        await Should.ThrowAsync<ArgumentException>(() => store.WriteAsync("../outside.txt", Content("x"), "text/plain", Token));
        await Should.ThrowAsync<ArgumentException>(() => store.OpenReadAsync("fleet/../../outside.txt", Token));
        await Should.ThrowAsync<ArgumentException>(() => store.DeleteAsync("/etc/passwd", Token));
    }

    [Fact]
    public async Task Creates_its_folder_with_the_first_object_only()
    {
        var store = new LocalFileStore(_root);

        store.Root.ShouldBe(Path.GetFullPath(_root));
        Directory.Exists(_root).ShouldBeFalse();
        (await store.OpenReadAsync("fleet/a.jpg", Token)).ShouldBeNull();
        await store.DeleteAsync("fleet/a.jpg", Token);
        Directory.Exists(_root).ShouldBeFalse();

        await store.WriteAsync("fleet/a.jpg", Content("photo"), "image/jpeg", Token);

        Directory.Exists(_root).ShouldBeTrue();
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    private static MemoryStream Content(string text) => new(Encoding.UTF8.GetBytes(text));

    private async Task<string> ReadAsync(IFileStore store, string key)
    {
        await using var stream = await store.OpenReadAsync(key, Token);
        stream.ShouldNotBeNull();
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync(Token);
    }
}
