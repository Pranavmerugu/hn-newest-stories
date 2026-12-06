// Placeholder for increment 1; the real composition root arrives in increment 6.
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.Run();

/// <summary>Exposed so WebApplicationFactory&lt;Program&gt; can boot the app in integration tests.</summary>
public partial class Program;
