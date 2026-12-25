using System.ComponentModel.DataAnnotations;

namespace RefitKeycloak.Infrastructure.External;

public sealed class ExternalApiOptions
{
    public const string Section = "ExternalApi";

    [Required]
    public Uri? BaseUrl { get; set; }

    [Range(typeof(TimeSpan), "00:00:00.1", "00:01:00")]
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(10);
}
