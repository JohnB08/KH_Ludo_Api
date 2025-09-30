using Microsoft.AspNetCore.Authentication;

namespace LudoApi.Models;

public sealed class UserKeyAuthenticationOptions : AuthenticationSchemeOptions
{
    public new const string DefaultScheme = "ApiKey";
    public string HeaderName { get; set; } = "x-api-key";
    public TimeProvider Clock = TimeProvider.System;
}