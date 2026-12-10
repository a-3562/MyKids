using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;

namespace MyKids.Api.Infrastructure.Extensions;

public static class OpenApiExtensions
{
    private const string BearerScheme = "Bearer";

    public static IServiceCollection AddOpenApiDocs(this IServiceCollection services)
    {
        // The OpenAPI generator reads these options (not the MVC ones), so enums show as strings there too.
        services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "MyKids API",
                    Version = "v1",
                    Description =
                        "E-commerce products, orders and payments.\n\n" +
                        "1. Call POST /auth/login (seeded: sara@mykids.local or admin@mykids.local).\n" +
                        "2. Click Authorize and paste the accessToken (without the word Bearer).\n" +
                        "3. Try endpoints under Products, Orders and Payments. Admin routes need the admin token."
                };

                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes[BearerScheme] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Paste the accessToken from /auth/login (without the word Bearer)."
                };
                return Task.CompletedTask;
            });

            // Query binding ignores case, so show query parameters in camelCase like the JSON bodies.
            options.AddOperationTransformer((operation, _, _) =>
            {
                foreach (var parameter in operation.Parameters?.OfType<OpenApiParameter>() ?? [])
                {
                    if (parameter is { In: ParameterLocation.Query, Name: { Length: > 0 } name })
                    {
                        parameter.Name = JsonNamingPolicy.CamelCase.ConvertName(name);
                    }
                }

                return Task.CompletedTask;
            });

            // Adds the lock icon (and a 401/403 response) only to endpoints that require a token.
            options.AddOperationTransformer((operation, context, _) =>
            {
                var metadata = context.Description.ActionDescriptor.EndpointMetadata;
                var requiresAuth = metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any();
                if (!requiresAuth)
                {
                    return Task.CompletedTask;
                }

                operation.Security ??= [];
                operation.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(BearerScheme, context.Document)] = []
                });

                operation.Responses ??= new OpenApiResponses();
                operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Missing or invalid token" });
                if (metadata.OfType<IAuthorizeData>().Any(a => !string.IsNullOrEmpty(a.Roles)))
                {
                    operation.Responses.TryAdd("403", new OpenApiResponse { Description = "Your role is not allowed" });
                }

                return Task.CompletedTask;
            });
        });

        return services;
    }

    /// <summary>Serves the OpenAPI document at /openapi/v1.json and Swagger UI at /swagger.</summary>
    public static WebApplication UseOpenApiDocs(this WebApplication app)
    {
        app.MapOpenApi().AllowAnonymous().DisableRateLimiting();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/openapi/v1.json", "MyKids API v1");
            options.DocumentTitle = "MyKids API";
            options.EnablePersistAuthorization();
            options.DisplayRequestDuration();
        });

        return app;
    }
}
