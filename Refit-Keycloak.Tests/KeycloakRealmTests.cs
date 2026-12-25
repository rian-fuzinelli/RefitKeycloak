using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using DotNet.Testcontainers.Builders;
using Testcontainers.Keycloak;

namespace RefitKeycloak.Tests;

/// <summary>The steps of the README against a real Keycloak: the realm in <c>keycloak/</c> issues tokens this API accepts.</summary>
public sealed class KeycloakRealmTests : IAsyncLifetime
{
    private readonly string _clientSecret = Guid.NewGuid().ToString("N");
    private readonly KeycloakContainer _keycloak;

    public KeycloakRealmTests() =>
        _keycloak = new KeycloakBuilder("quay.io/keycloak/keycloak:26.8.4")
            .WithEnvironment("API_CLIENT_SECRET", _clientSecret)
            .WithResourceMapping(FilePath.Of("realm-dev.json"), DirectoryPath.Of("/opt/keycloak/data/import/"))
            .WithCommand("--import-realm")
            .Build();

    public Task InitializeAsync() => _keycloak.StartAsync();

    public Task DisposeAsync() => _keycloak.DisposeAsync().AsTask();

    [Fact]
    public async Task TokenFromTheImportedRealm_IsAccepted()
    {
        var authority = new Uri(new Uri(_keycloak.GetBaseAddress()), "realms/dev").AbsoluteUri;
        await using var api = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Keycloak:Authority", authority);
            builder.UseSetting("Keycloak:Audience", "api-client");
            builder.UseSetting("Keycloak:RequireHttpsMetadata", "false");
        });
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await RequestTokenAsync(authority));

        var response = await client.GetAsync("/secure");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("api-client", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("client").GetString());
    }

    private async Task<string> RequestTokenAsync(string authority)
    {
        using var http = new HttpClient();
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = "api-client",
            ["client_secret"] = _clientSecret,
        });
        var response = await http.PostAsync($"{authority}/protocol/openid-connect/token", form);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("access_token").GetString()!;
    }
}
