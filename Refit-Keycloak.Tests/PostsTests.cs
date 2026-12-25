using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace RefitKeycloak.Tests;

public sealed class PostsTests : IDisposable
{
    private readonly ApiFactory _factory = new();

    [Fact]
    public async Task Posts_AreMappedFromTheExternalApi()
    {
        _factory.ExternalApi = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new[] { new { userId = 9, id = 1, title = "First", body = "not exposed" } }),
        });

        var posts = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/posts");

        var post = Assert.Single(posts.EnumerateArray());
        Assert.Equal(1, post.GetProperty("id").GetInt32());
        Assert.Equal("First", post.GetProperty("title").GetString());
        Assert.False(post.TryGetProperty("body", out _));
    }

    [Fact]
    public async Task ExternalApiError_Is502_WithoutLeakingDetails()
    {
        _factory.ExternalApi = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError) { Content = new StringContent("internal detail") });

        await AssertProblemAsync(HttpStatusCode.BadGateway, "internal detail");
    }

    [Fact]
    public async Task UnreachableExternalApi_Is502()
    {
        _factory.ExternalApi = _ => throw new HttpRequestException("connection refused by 10.0.0.7");

        await AssertProblemAsync(HttpStatusCode.BadGateway, "10.0.0.7");
    }

    [Fact]
    public async Task MalformedExternalResponse_Is502()
    {
        _factory.ExternalApi = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("<html>", null, "application/json") });

        await AssertProblemAsync(HttpStatusCode.BadGateway, "<html>");
    }

    [Fact]
    public async Task SlowExternalApi_Is504()
    {
        _factory.ExternalApi = async ct =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return new HttpResponseMessage();
        };

        await AssertProblemAsync(HttpStatusCode.GatewayTimeout, "Canceled");
    }

    public void Dispose() => _factory.Dispose();

    private async Task AssertProblemAsync(HttpStatusCode expected, string mustNotLeak)
    {
        var response = await _factory.CreateClient().GetAsync("/posts");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain(mustNotLeak, body, StringComparison.OrdinalIgnoreCase);
    }
}
