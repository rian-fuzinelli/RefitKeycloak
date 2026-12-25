using System.Security.Claims;
using RefitKeycloak.Api.Errors;
using RefitKeycloak.Api.Extensions;
using RefitKeycloak.Application.Interfaces;
using RefitKeycloak.Infrastructure;
using RefitKeycloak.Infrastructure.Auth;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure();
builder.Services.AddKeycloakAuthentication();
builder.Services.AddAuthorization();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ExternalServiceExceptionHandler>();
builder.Services.AddSwaggerDocumentation();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwaggerDocumentation();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok("Refit-Keycloak API online"));

app.MapGet("/posts", async (IPostService service, CancellationToken cancellationToken) =>
    Results.Ok(await service.GetPostsAsync(cancellationToken)));

app.MapGet("/secure", (ClaimsPrincipal user) => Results.Ok(new { subject = user.FindFirstValue("sub"), client = user.FindFirstValue("azp") }))
    .RequireAuthorization();

app.Run();

/// <summary>Entry point marker for WebApplicationFactory.</summary>
public partial class Program;
