using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Routing;
using static MemeCoinExchange.Tests.Features.Admin.AdminTesting;

namespace MemeCoinExchange.Tests.Features.Admin;

/// <summary>
/// Sweeps every endpoint the app maps under <c>/api/admin</c>, so an Admin endpoint added later is covered without
/// anyone remembering to add it here.
/// </summary>
public sealed class RequireAdminTests
{
    private const string AdminPrefix = "/api/admin";

    private static Task<(string Method, string Path)[]> AdminEndpointsAsync(TestExchange exchange) =>
        exchange.WithServiceAsync<EndpointDataSource, (string, string)[]>(endpoints => Task.FromResult(
            endpoints.Endpoints
                .OfType<RouteEndpoint>()
                .Where(e => ("/" + e.RoutePattern.RawText?.TrimStart('/')).StartsWith(AdminPrefix, StringComparison.Ordinal))
                .SelectMany(e => e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? [],
                    (e, method) => (method, PathOf(e.RoutePattern.RawText!)))
                .ToArray()));

    // Fills any route parameter (such as a ticker) with a real Coin, so the request reaches the endpoint's own checks.
    private static string PathOf(string pattern) =>
        "/" + Regex.Replace(pattern.Trim('/'), "{[^}]+}", "BRAAI");

    [Fact]
    public async Task Every_admin_endpoint_answers_403_to_a_non_admin_and_changes_nothing()
    {
        await using var braai = await BraaiExchange.StartAsync();
        var endpoints = await AdminEndpointsAsync(braai.Exchange);
        var before = await HoldingsAsync(braai.Exchange);

        Assert.Contains(("GET", "/api/admin"), endpoints);
        Assert.Contains(("PUT", "/api/admin/holdings"), endpoints);
        foreach (var (method, path) in endpoints)
        {
            var request = new HttpRequestMessage(new HttpMethod(method), path)
            {
                Content = new StringContent(
                    """{"user":"bob","holding":"rand","amount":"999999.00"}""", Encoding.UTF8, "application/json"),
            };

            var response = await braai.Exchange.CreateClient("bob").SendAsync(request, Cancellation);

            var problem = await ReadProblemAsync(response, HttpStatusCode.Forbidden);
            Assert.Equal("Only an Admin can do that", problem.Title);
        }
        Assert.Equal(before, await HoldingsAsync(braai.Exchange));
    }
}
