using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;

namespace KineticShield.Api.Tests.OpenApi;

/// <summary>The published OpenAPI document, checked against the design-first contract in docs/api/openapi.yaml.</summary>
public sealed class OpenApiTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    private const string DocumentPath = "/openapi/v1.json";
    private const string ApiPrefix = "/api/v1";

    [Fact]
    public async Task Every_endpoint_matches_the_contract()
    {
        using var client = factory.CreateClient();
        var published = Read(await client.GetStringAsync(new Uri(DocumentPath, UriKind.Relative)));
        var contract = Read(await File.ReadAllTextAsync(ContractFile())).ToDictionary(operation => operation.Endpoint);

        Assert.NotEmpty(published);
        Assert.All(published, operation =>
        {
            Assert.True(contract.TryGetValue(operation.Endpoint, out var designed), $"{operation.Endpoint} is not in openapi.yaml.");
            Assert.Equal(designed.Id, operation.Id);
            Assert.Subset(designed.StatusCodes, operation.StatusCodes);
        });
    }

    [Fact]
    public async Task Scalar_is_served_in_development()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/scalar", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData(DocumentPath)]
    [InlineData("/scalar")]
    public async Task Documentation_is_not_served_outside_development(string path)
    {
        await using var production = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Production")
            .UseTestSigningKey()
            .UseSetting("ConnectionStrings:Database", "Host=127.0.0.1;Port=1"));
        using var client = production.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static List<Operation> Read(string openApi)
    {
        var settings = new OpenApiReaderSettings();
        settings.AddYamlReader();
        var result = OpenApiDocument.Parse(openApi, settings: settings);
        Assert.Empty(result.Diagnostic?.Errors ?? []);

        return
        [
            .. from path in result.Document!.Paths
               from operation in path.Value.Operations ?? []
               // The contract puts /api/v1 in its server URL, so its paths leave it out.
               let endpoint = $"{operation.Key} {path.Key.Replace(ApiPrefix, "", StringComparison.Ordinal)}"
               select new Operation(endpoint, operation.Value.OperationId, [.. operation.Value.Responses!.Keys]),
        ];
    }

    private static string ContractFile()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "KineticShield.sln")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory!.FullName, "docs", "api", "openapi.yaml");
    }

    private sealed record Operation(string Endpoint, string? Id, HashSet<string> StatusCodes);
}
