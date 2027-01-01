using System.Text.Json;

namespace KineticShield.Api.Errors;

public static class ProblemDetailsSetup
{
    /// <summary>
    /// Problem Details for every error. Validation errors use the C# property names by default, so this
    /// turns them into the camelCase names that callers send, such as "email" and "contact.email".
    /// </summary>
    public static IServiceCollection AddKineticShieldProblemDetails(this IServiceCollection services) =>
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            // ASP.NET Core has no type for some statuses, such as 429, but the contract requires one.
            // RFC 9457 defines this value as "no more meaning than the status code".
            context.ProblemDetails.Type ??= "about:blank";

            if (context.ProblemDetails is HttpValidationProblemDetails validation)
            {
                validation.Errors = validation.Errors.ToDictionary(error => ToCamelCase(error.Key), error => error.Value);
            }
        });

    private static string ToCamelCase(string path) =>
        string.Join('.', path.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
