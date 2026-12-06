using HackerNews.Api.Configuration;
using HackerNews.Api.Constants;
using HackerNews.Api.Endpoints;
using HackerNews.Application;
using HackerNews.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddErrorHandling()
    .AddFrontendCors()
    .AddObservability(builder.Configuration);

builder.Services.AddValidation();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpLogging();
app.UseCors(FrontendCorsOptions.PolicyName);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks(ApiRoutes.Health);
app.MapStoriesEndpoints();

await app.RunAsync();

/// <summary>Exposed so WebApplicationFactory&lt;Program&gt; can boot the app in integration tests.</summary>
public partial class Program;
