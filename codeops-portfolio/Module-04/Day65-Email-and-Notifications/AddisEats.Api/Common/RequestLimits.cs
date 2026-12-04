namespace AddisEats.Api.Common;

public static class RequestLimits
{
    public const long MaxBodyBytes = 2 * 1024 * 1024;                   // every normal endpoint
    public const long MaxPhotoBytes = 5 * 1024 * 1024;                  // one photo
    public const long MaxUploadBodyBytes = MaxPhotoBytes + 64 * 1024;   // photo plus multipart overhead, for the two photo routes only
}