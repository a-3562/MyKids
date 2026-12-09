using MyKids.Api.Infrastructure.Data;
using MyKids.Api.Infrastructure.Extensions;

// Load settings from the repository's .env file if it exists.
// Real environment variables always win, and containers don't ship a .env file.
DotNetEnv.Env.TraversePath().NoClobber().Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApi();
builder.Services.AddOpenApi();
builder.Services.AddDatabase(builder.Configuration);

var app = builder.Build();

await app.InitializeDatabaseAsync();

// GlobalExceptionHandler does the logging; skip the middleware's own duplicate error log.
app.UseExceptionHandler(new ExceptionHandlerOptions { SuppressDiagnosticsCallback = _ => true });
app.UseStatusCodePages();

app.MapOpenApi();

app.UseHttpsRedirection();

app.MapControllers();

await app.RunAsync();

public partial class Program;
