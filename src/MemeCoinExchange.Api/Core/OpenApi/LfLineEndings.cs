using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace MemeCoinExchange.Core.OpenApi;

/// <summary>
/// Breaks every description in the OpenAPI document with LF alone. The generator that copies XML doc comments
/// into the document breaks their lines the way the building machine does, so a build on Windows rewrote
/// <c>web/openapi/exchange.json</c> with CRLF and left every student with a change they never made.
/// <c>AddOpenApi</c> registers the XML comment transformers before its own options, so these run after them.
/// </summary>
internal sealed class LfLineEndings : IOpenApiSchemaTransformer, IOpenApiOperationTransformer
{
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken)
    {
        InSchema(schema);
        return Task.CompletedTask;
    }

    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        InOperation(operation);
        return Task.CompletedTask;
    }

    public static void InSchema(OpenApiSchema schema) => InDescription(schema);

    /// <summary>The operation's summary and description, and those of its parameters, body and responses.</summary>
    public static void InOperation(OpenApiOperation operation)
    {
        operation.Summary = Lf(operation.Summary);
        operation.Description = Lf(operation.Description);
        foreach (var parameter in operation.Parameters ?? [])
        {
            InDescription(parameter);
        }
        InDescription(operation.RequestBody);
        foreach (var (_, response) in operation.Responses ?? [])
        {
            InDescription(response);
        }
    }

    // Only a description that holds a CR is set, so a reference never gains an override it didn't have.
    private static void InDescription(IOpenApiDescribedElement? element)
    {
        if (element?.Description is { } description && description.Contains('\r'))
        {
            element.Description = Lf(description);
        }
    }

    private static string? Lf(string? text) => text?.Replace("\r\n", "\n");
}
