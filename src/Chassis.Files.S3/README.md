# VincentAugerot.Chassis.Files.S3

The adapter of [Chassis.Files](https://www.nuget.org/packages/VincentAugerot.Chassis.Files) on an S3 bucket, with the AWS SDK: a bucket of Railway, Scaleway Object Storage or any store that speaks the S3 API, chosen by configuration only.

```csharp
using Chassis.Files;
using Chassis.Files.S3;

using var s3 = new S3FileStore(new S3FileStoreOptions
{
    Endpoint = "https://s3.fr-par.scw.cloud",
    Bucket = "files",
    Region = "fr-par",
    AccessKeyId = configuration["Files:S3:AccessKeyId"]!,
    SecretAccessKey = configuration["Files:S3:SecretAccessKey"]!,
});
IFileStore store = s3;
await store.WriteAsync("photos/2026/12/0193a6c2.jpg", upload, "image/jpeg", cancellationToken);
```

Part of [Chassis](https://github.com/vincentaugerot/chassis), runtime libraries extracted from a real application. MIT licence.
