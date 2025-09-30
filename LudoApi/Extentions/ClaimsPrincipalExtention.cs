using System.Security.Claims;
using LudoCore.Models.Records;

namespace LudoApi.Extentions;

public static class ClaimsPrincipalExtention
{
    public static Guid GetApiKeyFromClaim(this ClaimsPrincipal claimsPrincipal)
    {
        var key = claimsPrincipal.FindFirst("api_key")?.Value ?? throw new InvalidOperationException("Missing api key in header.");
        return Guid.Parse(key);
    }
}