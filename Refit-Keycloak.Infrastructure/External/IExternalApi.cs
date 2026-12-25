using Refit;

namespace RefitKeycloak.Infrastructure.External;

internal interface IExternalApi
{
    [Get("/posts")]
    Task<List<PostDto>> GetPostsAsync(CancellationToken cancellationToken);
}
