using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace RefitKeycloak.Infrastructure.Auth;

public static class KeycloakExtensions
{
    public static IServiceCollection AddKeycloakAuthentication(this IServiceCollection services)
    {
        services.AddOptions<KeycloakOptions>()
            .BindConfiguration(KeycloakOptions.Section)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<KeycloakOptions>>((bearer, keycloak) =>
            {
                bearer.Authority = keycloak.Value.Authority;
                bearer.Audience = keycloak.Value.Audience;
                bearer.RequireHttpsMetadata = keycloak.Value.RequireHttpsMetadata;
                bearer.MapInboundClaims = false; // Keep Keycloak's claim names (sub, azp, preferred_username).
                bearer.TokenValidationParameters.ValidAlgorithms = [SecurityAlgorithms.RsaSha256];
            });

        return services;
    }
}
