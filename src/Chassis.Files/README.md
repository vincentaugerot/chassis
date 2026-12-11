# VincentAugerot.Chassis.Files

A store of files by key, `IFileStore`: write an object once, read it as a stream, delete it. A key such as `photos/2026/12/0193a6c2.jpg` is checked (`FileKeys`) so that it never leaves the store. `LocalFileStore` keeps the objects in a local folder, for development and tests; [Chassis.Files.S3](https://www.nuget.org/packages/VincentAugerot.Chassis.Files.S3) adds an S3 bucket.

```csharp
using Chassis.Files;

IFileStore store = new LocalFileStore(".data/files");
await store.WriteAsync("photos/2026/12/0193a6c2.jpg", upload, "image/jpeg", cancellationToken);

await using var content = await store.OpenReadAsync("photos/2026/12/0193a6c2.jpg", cancellationToken);
```

Part of [Chassis](https://github.com/vincentaugerot/chassis), runtime libraries extracted from a real application. MIT licence.
