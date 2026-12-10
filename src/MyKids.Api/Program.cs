using Microsoft.Extensions.Options;
using MyKids.Api.Infrastructure.Data;
using MyKids.Api.Infrastructure.Extensions;

// Load settings from the repository's .env file if it exists.
// Real environment variables always win, and containers don't ship a .env file.
DotNetEnv.Env.TraversePath().NoClobber().Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApi();
builder.Services.AddOpenApiDocs();
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddHttpPolicies();
builder.Services.AddHealthChecksEndpoints();
builder.Services.AddFeatures();

var app = builder.Build();

// Fail on invalid settings (for example a weak JWT key) before touching the database.
app.Services.GetRequiredService<IStartupValidator>().Validate();

await app.InitializeDatabaseAsync();

// GlobalExceptionHandler does the logging; skip the middleware's own duplicate error log.
app.UseExceptionHandler(new ExceptionHandlerOptions { SuppressDiagnosticsCallback = _ => true });
app.UseStatusCodePages();

app.UseResponseCompression();
//app.UseHttpsRedirection();
app.UseRateLimiter();

app.UseOpenApiDocs();

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthCheckEndpoints();
app.MapControllers();

await app.RunAsync();

public partial class Program;
