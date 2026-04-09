using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ShareholderVoting.Api.OpenApi;

public sealed class DefaultErrorResponsesOperationFilter : IOperationFilter
{
    private static readonly Dictionary<string, (string Code, string Message)> KnownErrors = new()
    {
        ["400"] = ("VALIDATION_ERROR", "Request payload is invalid or violates a business rule."),
        ["401"] = ("UNAUTHORIZED", "Authentication token is missing or invalid."),
        ["403"] = ("FORBIDDEN", "Current user does not have enough role permissions."),
        ["404"] = ("NOT_FOUND", "Requested entity was not found."),
        ["409"] = ("STATE_CONFLICT", "Current workflow state blocks this operation."),
        ["410"] = ("TOKEN_EXPIRED", "Ticket or token has expired or was revoked."),
        ["429"] = ("RATE_LIMITED", "Too many requests from the same client."),
        ["500"] = ("INTERNAL_SERVER_ERROR", "Unexpected server error.")
    };

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        foreach (var (statusCode, example) in KnownErrors)
        {
            if (!operation.Responses.ContainsKey(statusCode))
            {
                operation.Responses[statusCode] = new OpenApiResponse { Description = example.Message };
            }

            operation.Responses[statusCode].Content ??= new Dictionary<string, OpenApiMediaType>();
            operation.Responses[statusCode].Content["application/json"] = new OpenApiMediaType
            {
                Schema = context.SchemaRepository.Schemas.TryGetValue("ApiErrorEnvelope", out var schema)
                    ? new OpenApiSchema { Reference = new OpenApiReference { Type = ReferenceType.Schema, Id = "ApiErrorEnvelope" } }
                    : context.SchemaGenerator.GenerateSchema(typeof(Common.ApiErrorEnvelope), context.SchemaRepository),
                Example = new OpenApiObject
                {
                    ["error"] = new OpenApiObject
                    {
                        ["code"] = new OpenApiString(example.Code),
                        ["message"] = new OpenApiString(example.Message),
                        ["correlationId"] = new OpenApiString("0HNF8M9TEST:00000001")
                    }
                }
            };
        }
    }
}
