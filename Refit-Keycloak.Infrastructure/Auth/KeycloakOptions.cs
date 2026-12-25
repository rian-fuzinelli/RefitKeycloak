using System.ComponentModel.DataAnnotations;

namespace RefitKeycloak.Infrastructure.Auth;

public sealed class KeycloakOptions
{
    public const string Section = "Keycloak";

    /// <summary>Realm URL, for example <c>https://sso.example.com/realms/my-realm</c>. Tokens must have it as issuer.</summary>
    [Required]
    public string Authority { get; set; } = string.Empty;

    /// <summary>Value the token must carry in <c>aud</c>. Keycloak only adds it through an audience mapper.</summary>
    [Required]
    public string Audience { get; set; } = string.Empty;

    /// <summary>Only for a local Keycloak over plain HTTP: signing keys fetched without TLS can be tampered with.</summary>
    public bool RequireHttpsMetadata { get; set; } = true;
}
