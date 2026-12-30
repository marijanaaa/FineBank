using Microsoft.OpenApi;

using Swashbuckle.AspNetCore.SwaggerGen;

namespace FineBank.Presentation.WebApi.OpenApi;

public class RequiredResponsePropertiesFilter : ISchemaFilter
{
    private const string ResponseSuffix = "ResponseDto";

    public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
    {
        if (schema is not OpenApiSchema { Properties: not null } response
            || !context.Type.Name.EndsWith(ResponseSuffix, StringComparison.Ordinal))
            return;

        response.Required = response.Properties.Keys.ToHashSet();
    }
}
