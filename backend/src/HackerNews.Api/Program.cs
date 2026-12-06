using HackerNews.Api.Configuration;
using HackerNews.Api.Constants;
using HackerNews.Api.Endpoints;
using HackerNews.Api.Security;
using HackerNews.Application;
using HackerNews.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddErrorHandling()
    .AddFrontendCors()
    .AddClientRateLimiting()
    .AddStrictTransportSecurity()
    .AddObservability(builder.Configuration);

builder.Services.AddValidation();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseSecurityHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();

// HTTPS is enforced by the host (App Service "HTTPS Only"), not by redirecting: API clients don't follow
// redirects reliably and a redirect would already have sent the request in clear text.
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpLogging();
app.UseCors(FrontendCorsOptions.PolicyName);
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks(ApiRoutes.Health);
app.MapStoriesEndpoints();

await app.RunAsync();

/// <summary>Exposed so WebApplicationFactory&lt;Program&gt; can boot the app in integration tests.</summary>
public partial class Program;
