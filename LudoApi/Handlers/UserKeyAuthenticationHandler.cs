using System.Security.Claims;
using System.Text.Encodings.Web;
using LudoApi.Interfaces;
using LudoApi.Models;
using LudoCore.Models.Records;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace LudoApi.Handlers;

public sealed class UserKeyAuthenticationHandler(IOptionsMonitor<UserKeyAuthenticationOptions> options, ILoggerFactory logger, UrlEncoder encoder,  IApiKeyStore<User> apiKeyStore) : AuthenticationHandler<UserKeyAuthenticationOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(Options.HeaderName, out var values))
            return Task.FromResult(AuthenticateResult.NoResult());
        var raw = values.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(raw))
            return Task.FromResult(AuthenticateResult.NoResult());
        if (!Guid.TryParse(raw, out var key))
            return Task.FromResult(AuthenticateResult.Fail("Invalid API key format."));

        if (!apiKeyStore.Contains(key))
            return Task.FromResult(AuthenticateResult.Fail("Invalid API key."));
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, key.ToString()),
            new Claim("api_key", key.ToString())
        };

        var identity  = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket    = new AuthenticationTicket(principal, Scheme.Name);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
    
    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = $"{UserKeyAuthenticationOptions.DefaultScheme} realm=\"api\"";
        return Task.CompletedTask;
    }
}