using System.Net;
using System.Net.Http.Json;
using static MemeCoinExchange.Tests.Features.Admin.AdminTesting;

namespace MemeCoinExchange.Tests.Features.Admin;

public sealed class HoldingEditorEndpointsTests
{
    private sealed record SavedHolding(string User, string Holding, string Amount);

    private static Task<HttpResponseMessage> SetAsync(BraaiExchange braai, object edit, string asUser = "alice") =>
        braai.Exchange.CreateClient(asUser).PutAsJsonAsync("/api/admin/holdings", edit, Cancellation);

    private static async Task AssertRefusedAsync(
        BraaiExchange braai,
        object edit,
        HttpStatusCode status,
        string message)
    {
        var before = await HoldingsAsync(braai.Exchange);

        var problem = await ReadProblemAsync(await SetAsync(braai, edit), status);

        Assert.Equal(new Dictionary<string, string[]> { ["amount"] = [message] }, problem.Errors);
        Assert.Equal(before, await HoldingsAsync(braai.Exchange));
    }

    [Fact]
    public async Task Sets_a_users_rand_to_exactly_the_amount_typed()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var response = await SetAsync(braai, new { user = "bob", holding = "rand", amount = "1234.56" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            new SavedHolding("bob", "rand", "1234.56"),
            await response.Content.ReadFromJsonAsync<SavedHolding>(Cancellation));
        Assert.Contains($"{braai.Bob.Id}  R1,234.56", await HoldingsAsync(braai.Exchange));
    }

    [Fact]
    public async Task Gives_a_user_a_holding_of_a_coin_they_held_none_of()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var response = await SetAsync(braai, new { user = "bob", holding = "BRAAI", amount = "12.5" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            [$"{braai.Bob.Id}  R10,000.00", $"{braai.Bob.Id} {braai.Braai.Id} 12.5"],
            (await HoldingsAsync(braai.Exchange)).Where(h => h.StartsWith($"{braai.Bob.Id} ", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task Replaces_a_holding_of_a_coin_down_to_a_millionth()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var response = await SetAsync(braai, new { user = "chloe", holding = "BRAAI", amount = "0.000001" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains($"{braai.Chloe.Id} {braai.Braai.Id} 0.000001", await HoldingsAsync(braai.Exchange));
    }

    [Fact]
    public async Task Zero_is_allowed()
    {
        await using var braai = await BraaiExchange.StartAsync();

        var response = await SetAsync(braai, new { user = "bob", holding = "rand", amount = "0" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains($"{braai.Bob.Id}  R0.00", await HoldingsAsync(braai.Exchange));
    }

    [Fact]
    public async Task Refuses_negative_rand_and_keeps_the_holding()
    {
        await using var braai = await BraaiExchange.StartAsync();

        await AssertRefusedAsync(
            braai,
            new { user = "bob", holding = "rand", amount = "-1.00" },
            HttpStatusCode.UnprocessableEntity,
            "Enter zero or more");
    }

    [Fact]
    public async Task Refuses_a_negative_amount_of_a_coin()
    {
        await using var braai = await BraaiExchange.StartAsync();

        await AssertRefusedAsync(
            braai,
            new { user = "chloe", holding = "BRAAI", amount = "-5" },
            HttpStatusCode.UnprocessableEntity,
            "Enter zero or more");
    }

    [Theory]
    [InlineData("rand", "-100000000000000000000", "Enter zero or more")]
    [InlineData("BRAAI", "-10000000000000", "Enter zero or more")]
    [InlineData("rand", "100000000000000000000", "Enter a smaller amount")]
    [InlineData("BRAAI", "10000000000000", "Enter a smaller amount")]
    public async Task Refuses_an_amount_too_large_to_hold_and_keeps_the_holding(
        string holding,
        string amount,
        string message)
    {
        await using var braai = await BraaiExchange.StartAsync();

        await AssertRefusedAsync(
            braai,
            new { user = "chloe", holding, amount },
            HttpStatusCode.UnprocessableEntity,
            message);
    }

    [Fact]
    public async Task Refuses_rand_past_the_cent()
    {
        await using var braai = await BraaiExchange.StartAsync();

        await AssertRefusedAsync(
            braai,
            new { user = "bob", holding = "rand", amount = "1.234" },
            HttpStatusCode.BadRequest,
            "Use no more than 2 decimal places");
    }

    [Fact]
    public async Task Refuses_a_coin_past_the_millionth_and_creates_no_holding()
    {
        await using var braai = await BraaiExchange.StartAsync();

        await AssertRefusedAsync(
            braai,
            new { user = "bob", holding = "BRAAI", amount = "1.1234567" },
            HttpStatusCode.BadRequest,
            "Use no more than 6 decimal places");
    }

    [Fact]
    public async Task Refuses_an_amount_that_isnt_a_number()
    {
        await using var braai = await BraaiExchange.StartAsync();

        await AssertRefusedAsync(
            braai,
            new { user = "bob", holding = "rand", amount = "lots" },
            HttpStatusCode.BadRequest,
            "Enter a number");
    }

    [Fact]
    public async Task Refuses_a_coin_amount_that_isnt_a_number()
    {
        await using var braai = await BraaiExchange.StartAsync();

        await AssertRefusedAsync(
            braai,
            new { user = "bob", holding = "BRAAI", amount = "lots" },
            HttpStatusCode.BadRequest,
            "Enter a number");
    }

    [Fact]
    public async Task A_missing_amount_is_not_a_number()
    {
        await using var braai = await BraaiExchange.StartAsync();

        await AssertRefusedAsync(
            braai,
            new { user = "bob", holding = "rand" },
            HttpStatusCode.BadRequest,
            "Enter a number");
    }

    [Theory]
    [InlineData("nobody")]
    [InlineData(null)]
    public async Task An_unknown_or_missing_user_is_not_found(string? user)
    {
        await using var braai = await BraaiExchange.StartAsync();
        var before = await HoldingsAsync(braai.Exchange);

        var response = await SetAsync(braai, new { user, holding = "rand", amount = "1.00" });

        Assert.Equal("User not found", (await ReadProblemAsync(response, HttpStatusCode.NotFound)).Title);
        Assert.Equal(before, await HoldingsAsync(braai.Exchange));
    }

    [Theory]
    [InlineData("NOPE")]
    [InlineData(null)]
    public async Task An_unknown_or_missing_coin_is_not_found(string? holding)
    {
        await using var braai = await BraaiExchange.StartAsync();
        var before = await HoldingsAsync(braai.Exchange);

        var response = await SetAsync(braai, new { user = "bob", holding, amount = "1" });

        Assert.Equal("Coin not found", (await ReadProblemAsync(response, HttpStatusCode.NotFound)).Title);
        Assert.Equal(before, await HoldingsAsync(braai.Exchange));
    }

    [Fact]
    public async Task A_non_admin_cannot_set_even_their_own_holding()
    {
        await using var braai = await BraaiExchange.StartAsync();
        var before = await HoldingsAsync(braai.Exchange);

        var response = await SetAsync(braai, new { user = "bob", holding = "rand", amount = "999999.00" }, asUser: "bob");

        Assert.Equal("Only an Admin can do that", (await ReadProblemAsync(response, HttpStatusCode.Forbidden)).Title);
        Assert.Equal(before, await HoldingsAsync(braai.Exchange));
    }
}
