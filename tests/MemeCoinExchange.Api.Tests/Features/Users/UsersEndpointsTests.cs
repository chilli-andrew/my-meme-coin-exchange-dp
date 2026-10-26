using System.Net;
using System.Net.Http.Json;

namespace MemeCoinExchange.Tests.Features.Users;

public sealed class UsersEndpointsTests
{
    private sealed record UserView(string Handle, bool IsAdmin);

    private sealed record ValidationProblem(Dictionary<string, string[]> Errors);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static async Task<TestExchange> StartWithAliceAndBobAsync()
    {
        var exchange = await TestExchange.StartAsync();
        await exchange.CreateUserAsync("alice", isAdmin: true);
        await exchange.CreateUserAsync("bob");
        return exchange;
    }

    private static async Task<UserView> GetCurrentUserAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<UserView>("/api/users/current", Cancellation))!;

    [Fact]
    public async Task The_switcher_lists_every_user_with_whether_they_are_an_admin()
    {
        await using var exchange = await StartWithAliceAndBobAsync();

        var users = await exchange.CreateClient().GetFromJsonAsync<UserView[]>("/api/users", Cancellation);

        Assert.Equal([new UserView("alice", true), new UserView("bob", false)], users!);
    }

    [Fact]
    public async Task With_no_cookie_the_current_user_is_alice()
    {
        await using var exchange = await StartWithAliceAndBobAsync();

        var current = await GetCurrentUserAsync(exchange.CreateClient());

        Assert.Equal(new UserView("alice", true), current);
    }

    [Fact]
    public async Task With_an_unknown_cookie_the_current_user_is_alice()
    {
        await using var exchange = await StartWithAliceAndBobAsync();

        var current = await GetCurrentUserAsync(exchange.CreateClient(asUser: "mallory"));

        Assert.Equal("alice", current.Handle);
    }

    [Fact]
    public async Task The_current_user_is_flagged_as_an_admin_so_the_nav_can_show_the_admin_link()
    {
        await using var exchange = await StartWithAliceAndBobAsync();

        var alice = await GetCurrentUserAsync(exchange.CreateClient(asUser: "alice"));
        var bob = await GetCurrentUserAsync(exchange.CreateClient(asUser: "bob"));

        Assert.True(alice.IsAdmin);
        Assert.False(bob.IsAdmin);
    }

    [Fact]
    public async Task Switching_user_sets_an_http_only_cookie_and_later_requests_act_as_that_user()
    {
        await using var exchange = await StartWithAliceAndBobAsync();
        var browser = exchange.CreateClient();

        var response = await browser.PutAsJsonAsync("/api/users/current", new { handle = "bob" }, Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new UserView("bob", false), await response.Content.ReadFromJsonAsync<UserView>(Cancellation));
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith("current-user=bob;", cookie, StringComparison.Ordinal);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("bob", (await GetCurrentUserAsync(browser)).Handle);
    }

    [Fact]
    public async Task Switching_to_a_handle_that_isnt_a_user_is_rejected_and_keeps_the_current_user()
    {
        await using var exchange = await StartWithAliceAndBobAsync();
        var browser = exchange.CreateClient(asUser: "bob");

        var response = await browser.PutAsJsonAsync(
            "/api/users/current", new { handle = "mallory" }, Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblem>(Cancellation);
        Assert.Equal(["Unknown User"], problem!.Errors["handle"]);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.Equal("bob", (await GetCurrentUserAsync(browser)).Handle);
    }

    [Fact]
    public async Task An_unknown_api_path_is_not_found()
    {
        await using var exchange = await StartWithAliceAndBobAsync();

        var response = await exchange.CreateClient().GetAsync("/api/nope", Cancellation);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
