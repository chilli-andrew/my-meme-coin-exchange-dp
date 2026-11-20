using MemeCoinExchange.Core.OpenApi;
using Microsoft.OpenApi;

namespace MemeCoinExchange.Tests.Core.OpenApi;

public sealed class LfLineEndingsTests
{
    private const string Crlf = "first line\r\nsecond line";
    private const string Lf = "first line\nsecond line";

    [Fact]
    public void Breaks_a_schema_description_with_lf()
    {
        var schema = new OpenApiSchema { Description = Crlf };

        LfLineEndings.InSchema(schema);

        Assert.Equal(Lf, schema.Description);
    }

    [Fact]
    public void Breaks_every_description_in_an_operation_with_lf()
    {
        var operation = new OpenApiOperation
        {
            Summary = Crlf,
            Description = Crlf,
            Parameters = [new OpenApiParameter { Name = "range", Description = Crlf }],
            RequestBody = new OpenApiRequestBody { Description = Crlf },
            Responses = new OpenApiResponses { ["200"] = new OpenApiResponse { Description = Crlf } },
        };

        LfLineEndings.InOperation(operation);

        Assert.Equal(Lf, operation.Summary);
        Assert.Equal(Lf, operation.Description);
        Assert.Equal(Lf, operation.Parameters[0].Description);
        Assert.Equal(Lf, operation.RequestBody.Description);
        Assert.Equal(Lf, operation.Responses["200"].Description);
    }

    [Fact]
    public void Leaves_an_operation_without_descriptions_alone()
    {
        var operation = new OpenApiOperation();

        LfLineEndings.InOperation(operation);

        Assert.Null(operation.Summary);
        Assert.Null(operation.Description);
    }

    // CI builds on Linux, where this always passes; it fails on a Windows machine if the fix stops applying.
    [Fact]
    public async Task The_served_document_has_no_crlf_in_its_descriptions()
    {
        await using var exchange = await TestExchange.StartAsync();

        var document = await exchange.CreateClient()
            .GetStringAsync("/openapi/v1.json", TestContext.Current.CancellationToken);

        Assert.Contains(@"its delisted\nerror", document);
        Assert.DoesNotContain(@"\r\n", document);
    }
}
