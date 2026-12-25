using RefitKeycloak.Application.Errors;
using RefitKeycloak.Domain.Entities;

namespace RefitKeycloak.Application.Interfaces;

public interface IPostService
{
    /// <exception cref="ExternalServiceException">The external API failed or did not answer in time.</exception>
    Task<IReadOnlyList<Post>> GetPostsAsync(CancellationToken cancellationToken);
}
