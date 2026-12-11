using Chassis.Files.S3;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

namespace Chassis.Files.S3.Tests;

// A local store of the S3 API for the tests of the adapter of a bucket: rclone serve s3 (MIT) over a folder of its container, whose
// folder files is the bucket. Path-style URLs only. One container per test class that takes it as its fixture,
// IClassFixture<LocalS3Store>: its content goes with it.
public sealed class LocalS3Store : IAsyncLifetime
{
    public const string Bucket = "files";

    private const string AccessKeyId = "test";

    private const string SecretAccessKey = "test-secret";

    private const int Port = 9000;

    // Pinned by digest (multi-architecture index): the tag alone could change the store under the tests.
    private readonly IContainer _container = new ContainerBuilder("rclone/rclone:1.71@sha256:3103526c506266a9ecdf064efe99bf3677d92ef6407af124d8c56b4f49cbaa51")
        .WithEntrypoint("sh", "-c", $"mkdir -p /data/{Bucket} && exec rclone serve s3 /data --addr :{Port} --auth-key {AccessKeyId},{SecretAccessKey}")
        .WithPortBinding(Port, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(Port))
        .Build();

    public string Endpoint => $"http://{_container.Hostname}:{_container.GetMappedPublicPort(Port)}";

    // The settings of the adapter for the bucket.
    public S3FileStoreOptions Options => new()
    {
        Endpoint = Endpoint,
        Bucket = Bucket,
        Region = "auto",
        AccessKeyId = AccessKeyId,
        SecretAccessKey = SecretAccessKey,
        ForcePathStyle = true,
    };

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public ValueTask DisposeAsync() => _container.DisposeAsync();
}
