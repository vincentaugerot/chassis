using System.Text;
using Chassis.Files.S3;

namespace Chassis.Files.S3.Tests;

// The adapter of an S3 bucket against a local store of the S3 API (rclone serve s3), as the bucket of Railway would answer it.
public sealed class S3FileStoreTests(LocalS3Store s3) : IClassFixture<LocalS3Store>
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Writes_an_object_then_reads_it_back()
    {
        using var store = new S3FileStore(s3.Options);
        var key = $"fleet/2026/12/{Guid.NewGuid()}.jpg";

        await store.WriteAsync(key, new MemoryStream(Encoding.UTF8.GetBytes("une photo")), "image/jpeg", Token);

        (await ReadAsync(store, key)).ShouldBe("une photo");
    }

    // An object larger than a part of the SDK, as a photo of a few megabytes.
    [Fact]
    public async Task Writes_and_reads_an_object_of_several_megabytes()
    {
        using var store = new S3FileStore(s3.Options);
        var key = $"fleet/2026/12/{Guid.NewGuid()}.bin";
        var content = new byte[6 * 1024 * 1024 + 17];
        Random.Shared.NextBytes(content);

        await store.WriteAsync(key, new MemoryStream(content), "application/octet-stream", Token);

        await using var read = await store.OpenReadAsync(key, Token);
        using var copy = new MemoryStream();
        await read.ShouldNotBeNull().CopyToAsync(copy, Token);
        copy.ToArray().ShouldBe(content);
    }

    [Fact]
    public async Task Reads_null_for_a_key_without_object()
    {
        using var store = new S3FileStore(s3.Options);

        (await store.OpenReadAsync($"fleet/missing/{Guid.NewGuid()}.jpg", Token)).ShouldBeNull();
    }

    [Fact]
    public async Task Deletes_an_object_and_deleting_it_again_is_harmless()
    {
        using var store = new S3FileStore(s3.Options);
        var key = $"fleet/2026/12/{Guid.NewGuid()}.jpg";
        await store.WriteAsync(key, new MemoryStream([1, 2, 3]), "image/jpeg", Token);

        await store.DeleteAsync(key, Token);
        await store.DeleteAsync(key, Token);

        (await store.OpenReadAsync(key, Token)).ShouldBeNull();
    }

    [Fact]
    public async Task Refuses_a_key_that_no_store_accepts()
    {
        using var store = new S3FileStore(s3.Options);

        await Should.ThrowAsync<ArgumentException>(() => store.WriteAsync("../outside", new MemoryStream([1]), "text/plain", Token));
    }

    [Fact]
    public void Refuses_settings_that_name_no_bucket()
    {
        Should.Throw<ArgumentException>(() => new S3FileStore(new S3FileStoreOptions { Endpoint = s3.Endpoint }))
            .Message.ShouldContain("Bucket, AccessKeyId, SecretAccessKey");
    }

    private static async Task<string> ReadAsync(S3FileStore store, string key)
    {
        await using var stream = await store.OpenReadAsync(key, Token);
        using var reader = new StreamReader(stream.ShouldNotBeNull());
        return await reader.ReadToEndAsync(Token);
    }
}
