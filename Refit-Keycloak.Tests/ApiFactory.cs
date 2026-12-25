using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace RefitKeycloak.Tests;

/// <summary>
/// The real API with two replacements: the realm's published keys (a local RSA key) and the network under the Refit client.
/// Token validation itself runs as in production.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string Issuer = "https://keycloak.test/realms/dev";
    public const string Audience = "api-client";

    private readonly RsaSecurityKey _key = new(RSA.Create(2048)) { KeyId = "test-key" };

    public Func<CancellationToken, Task<HttpResponseMessage>> ExternalApi { get; set; } =
        _ => throw new InvalidOperationException("The test did not configure the external API.");

    public string Token(string issuer = Issuer, string? audience = Audience, TimeSpan? expiresIn = null, SecurityKey? signedBy = null)
    {
        var expires = DateTime.UtcNow + (expiresIn ?? TimeSpan.FromMinutes(5));
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            NotBefore = expires.AddHours(-1),
            IssuedAt = expires.AddHours(-1),
            Expires = expires,
            Subject = new ClaimsIdentity([new Claim("sub", "user-1"), new Claim("azp", Audience)]),
            SigningCredentials = new SigningCredentials(signedBy ?? _key, SecurityAlgorithms.RsaSha256),
        });
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Keycloak:Authority", Issuer);
        builder.UseSetting("Keycloak:Audience", Audience);
        builder.UseSetting("ExternalApi:BaseUrl", "https://posts.test");
        builder.UseSetting("ExternalApi:Timeout", "00:00:01");
        builder.ConfigureTestServices(services =>
        {
            var realm = new OpenIdConnectConfiguration { Issuer = Issuer };
            realm.SigningKeys.Add(_key);
            services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options => options.Configuration = realm);
            services.ConfigureHttpClientDefaults(http => http.ConfigurePrimaryHttpMessageHandler(() => new StubHandler(this)));
        });
    }

    private sealed class StubHandler(ApiFactory factory) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("https://posts.test/posts", request.RequestUri!.AbsoluteUri);
            var response = await factory.ExternalApi(cancellationToken);
            response.RequestMessage = request; // As the real handler does; Refit reads it to build its errors.
            return response;
        }
    }
}
