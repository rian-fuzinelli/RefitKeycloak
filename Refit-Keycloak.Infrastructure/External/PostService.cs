using Refit;
using RefitKeycloak.Application.Errors;
using RefitKeycloak.Application.Interfaces;
using RefitKeycloak.Domain.Entities;

namespace RefitKeycloak.Infrastructure.External;

internal sealed class PostService(IExternalApi api) : IPostService
{
    public async Task<IReadOnlyList<Post>> GetPostsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var posts = await api.GetPostsAsync(cancellationToken);
            return [.. posts.Select(p => new Post { Id = p.Id, Title = p.Title })];
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw; // The caller gave up; this is not a failure of the external API.
        }
        catch (Exception ex) when (IsTimeout(ex))
        {
            throw new ExternalServiceException("The posts API did not answer in time.", timedOut: true, ex);
        }
        catch (Exception ex) when (ex is ApiException or HttpRequestException)
        {
            throw new ExternalServiceException("The posts API failed.", timedOut: false, ex);
        }
    }

    // HttpClient.Timeout surfaces as a cancellation, which Refit may wrap.
    private static bool IsTimeout(Exception ex) => ex is OperationCanceledException || ex.InnerException is OperationCanceledException;
}
