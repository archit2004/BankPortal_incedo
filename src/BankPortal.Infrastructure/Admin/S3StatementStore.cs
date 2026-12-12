using Amazon.S3;
using Amazon.S3.Model;
using BankPortal.Application.Admin;
using Microsoft.Extensions.Configuration;

namespace BankPortal.Infrastructure.Admin;

public class S3StatementStore(IAmazonS3 s3, IConfiguration config) : IStatementStore
{
    public async Task<string> SaveAsync(string key, string csv, CancellationToken ct)
    {
        var bucket = config["Aws:Bucket"];
        if (string.IsNullOrWhiteSpace(bucket))
            throw new InvalidOperationException(
                "S3 export is not configured: set AWS_BUCKET (Aws:Bucket) and the AWS credentials.");

        await s3.PutObjectAsync(new PutObjectRequest
        {
            BucketName = bucket,
            Key = key,
            ContentBody = csv,
            ContentType = "text/csv"
        }, ct);

        return s3.GetPreSignedURL(new GetPreSignedUrlRequest
        {
            BucketName = bucket,
            Key = key,
            Expires = DateTime.UtcNow.AddMinutes(10)
        });
    }
}
