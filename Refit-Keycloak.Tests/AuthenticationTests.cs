using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;

namespace RefitKeycloak.Tests;

public sealed class AuthenticationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Secure_WithoutAToken_Is401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await GetSecureAsync(token: null)).StatusCode);

    [Fact]
    public async Task Secure_WithAValidToken_ReturnsTheCaller()
    {
        var response = await GetSecureAsync(factory.Token());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var caller = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("user-1", caller.GetProperty("subject").GetString());
    }

    [Fact]
    public async Task Secure_WithATokenForAnotherAudience_Is401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await GetSecureAsync(factory.Token(audience: "account"))).StatusCode);

    [Fact]
    public async Task Secure_WithATokenFromAnotherRealm_Is401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await GetSecureAsync(factory.Token(issuer: "https://keycloak.test/realms/other"))).StatusCode);

    [Fact]
    public async Task Secure_WithAnExpiredToken_Is401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await GetSecureAsync(factory.Token(expiresIn: TimeSpan.FromMinutes(-10)))).StatusCode);

    [Fact]
    public async Task Secure_WithATokenSignedByAnotherKey_Is401()
    {
        using var rsa = RSA.Create(2048);
        var forged = factory.Token(signedBy: new RsaSecurityKey(rsa) { KeyId = "test-key" });

        Assert.Equal(HttpStatusCode.Unauthorized, (await GetSecureAsync(forged)).StatusCode);
    }

    [Fact]
    public async Task Swagger_IsNotExposedOutsideDevelopment() =>
        Assert.Equal(HttpStatusCode.NotFound, (await factory.CreateClient().GetAsync("/swagger/v1/swagger.json")).StatusCode);

    private Task<HttpResponseMessage> GetSecureAsync(string? token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = token is null ? null : new AuthenticationHeaderValue("Bearer", token);
        return client.GetAsync("/secure");
    }
}
