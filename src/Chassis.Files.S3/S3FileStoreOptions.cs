namespace Chassis.Files.S3;

// Where the bucket is and how to reach it: the variables that Railway gives a bucket (ENDPOINT, BUCKET, REGION, ACCESS_KEY_ID,
// SECRET_ACCESS_KEY), or those of Scaleway, such as https://s3.fr-par.scw.cloud in the region fr-par.
public sealed class S3FileStoreOptions
{
    // The address of the S3 API, such as https://storage.railway.app.
    public string Endpoint { get; set; } = "";

    public string Bucket { get; set; } = "";

    // The region that signs the requests: auto for a bucket of Railway, fr-par for Scaleway.
    public string Region { get; set; } = "auto";

    public string AccessKeyId { get; set; } = "";

    public string SecretAccessKey { get; set; } = "";

    // True for a store that only takes the bucket in the path of its URLs, such as rclone serve s3 in development; false, the bucket in
    // the host name, for Railway and Scaleway.
    public bool ForcePathStyle { get; set; }

    // The settings missing, by their name, for a message that says which ones to give.
    public IReadOnlyList<string> Missing() =>
        [
            .. new (string Name, string Value)[]
            {
                (nameof(Endpoint), Endpoint),
                (nameof(Bucket), Bucket),
                (nameof(Region), Region),
                (nameof(AccessKeyId), AccessKeyId),
                (nameof(SecretAccessKey), SecretAccessKey),
            }.Where(setting => string.IsNullOrWhiteSpace(setting.Value)).Select(setting => setting.Name),
        ];
}
