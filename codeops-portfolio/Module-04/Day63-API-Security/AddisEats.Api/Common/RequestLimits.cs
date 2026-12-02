namespace AddisEats.Api.Common;

public static class RequestLimits
{
    public const long MaxBodyBytes = 2 * 1024 * 1024;   // 2 MB. An upload endpoint raises it for itself on Day 64.
}