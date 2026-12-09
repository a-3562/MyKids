using MyKids.Api.Infrastructure.Data;
using MyKids.Api.Infrastructure.Extensions;

// Local development: load settings from the repository's .env file if it exists.
// Real environment variables always win, and containers don't ship a .env file.
DotNetEnv.Env.TraversePath().NoClobber().Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddDatabase(builder.Configuration);

var app = builder.Build();

await app.InitializeDatabaseAsync();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

await app.RunAsync();

public partial class Program;
