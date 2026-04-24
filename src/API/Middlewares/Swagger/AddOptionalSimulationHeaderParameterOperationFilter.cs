using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Herkules.Platform.API.Core.Swagger;

internal class AddOptionalSimulationHeaderParameterOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (operation.Parameters == null)
            operation.Parameters = new List<OpenApiParameter>();

        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "X-Simulation",
            In = ParameterLocation.Header,
            Description = "Enable / Disable simulation mode for this request. If not present, the default value from appsettings is used.",
            Required = false,
            Schema = new OpenApiSchema
            {
                Type = "boolean",
                Enum = new List<IOpenApiAny>
                {
                    new OpenApiString("true"),
                    new OpenApiString("false")
                }
            }
        });
    }
}