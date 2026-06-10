using System.Reflection;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();

if (builder.Environment.IsDevelopment())
    builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseStaticFiles();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi("/openapi/{documentName}.json");
    app.MapScalarApiReference("/openapi", options =>
    {
        options.WithOpenApiRoutePattern("/openapi/{documentName}.json");
    });
}

var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString();

app.MapGet("/health", () => new { status = "healthy", version });

// 401 until Microsoft OAuth (ARCHITECTURE §6.2) is wired.
app.MapGet("/api/auth/me", () => Results.Unauthorized());

app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallback("/openapi/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();

// Exposes the implicit Program class so WebApplicationFactory<Program> can boot the
// app from the integration test project (top-level statements make it internal otherwise).
public partial class Program { }
