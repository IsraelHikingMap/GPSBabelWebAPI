using GpsBabelWebApi;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference();
app.MapHealthChecks("/api/health");
app.MapPost("/", GpsBabelEndpoint.Post).DisableAntiforgery();

app.Run();
