using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Refit;
using RefitKeycloak.Application.Interfaces;
using RefitKeycloak.Infrastructure.External;

namespace RefitKeycloak.Infrastructure;

public static class InfrastructureDependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddOptions<ExternalApiOptions>()
            .BindConfiguration(ExternalApiOptions.Section)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services
            .AddRefitClient<IExternalApi>()
            .ConfigureHttpClient((provider, client) =>
            {
                var options = provider.GetRequiredService<IOptions<ExternalApiOptions>>().Value;
                client.BaseAddress = options.BaseUrl;
                client.Timeout = options.Timeout;
            });

        services.AddScoped<IPostService, PostService>();
        return services;
    }
}
