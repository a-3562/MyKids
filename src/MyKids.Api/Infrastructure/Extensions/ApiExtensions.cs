using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using FluentValidation;
using Microsoft.AspNetCore.WebUtilities;
using MyKids.Api.Common.Errors;
using MyKids.Api.Common.Validation;

namespace MyKids.Api.Infrastructure.Extensions;

public static class ApiExtensions
{
    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        services
            .AddControllers(options =>
            {
                options.Filters.Add<FluentValidationFilter>();
                // Required fields are FluentValidation's job; this avoids a duplicate
                // "The X field is required." error next to the real one.
                options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
            })
            .AddJsonOptions(options =>
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Instance ??=
                    $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";
                context.ProblemDetails.Title ??= ReasonPhrases.GetReasonPhrase(context.ProblemDetails.Status ?? 500);
                context.ProblemDetails.Extensions.TryAdd("traceId", context.HttpContext.TraceIdentifier);
            });

        services.AddExceptionHandler<GlobalExceptionHandler>();

        // Error keys match the camelCase JSON the client sent (for example "pageSize", not "PageSize").
        ValidatorOptions.Global.PropertyNameResolver = (_, member, _) =>
            member is null ? null : JsonNamingPolicy.CamelCase.ConvertName(member.Name);
        ValidatorOptions.Global.DisplayNameResolver = (_, member, _) =>
            member is null ? null : ToDisplayName(member.Name);
        services.AddValidatorsFromAssemblyContaining<Program>(includeInternalTypes: true);

        return services;
    }

    /// <summary>"PageSize" becomes "Page size", used in messages such as "'Page size' must be ...".</summary>
    private static string ToDisplayName(string name)
    {
        var words = Regex.Split(name, "(?<=[a-z0-9])(?=[A-Z])");
        return string.Join(' ', words.Select((word, i) => i == 0 ? word : word.ToLowerInvariant()));
    }
}
