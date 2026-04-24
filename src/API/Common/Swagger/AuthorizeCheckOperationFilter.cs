using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using GearNexus.DeviationReleases.API.Auth;
using GearNexus.DeviationReleases.API.Common;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace GearNexus.DeviationReleases.API.Common.Swagger;

/// <summary>
/// Represents a filter to modify Swagger/OpenAPI operation metadata by applying
/// authorization-related annotations, such as marking endpoints that require
/// authorization and adding corresponding response codes and security requirements.
/// </summary>
internal class AuthorizeCheckOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
        var hasAuthorize = metadata.Any(m => m is IAuthorizeData);

        if (!hasAuthorize)
            return;

        // Visual indicator that authorization is required
        if (!string.IsNullOrEmpty(operation.Summary) && !operation.Summary.StartsWith("🔒"))
        {
            operation.Summary = $"🔒 {operation.Summary}";
        }

        if (!operation.Responses.ContainsKey("401"))
            operation.Responses.Add("401", new OpenApiResponse { Description = "Unauthorized" });
        if (!operation.Responses.ContainsKey("403"))
            operation.Responses.Add("403", new OpenApiResponse { Description = "Forbidden" });

        var authorizeAttributes = metadata.OfType<IAuthorizeData>().ToList();
        
        if (authorizeAttributes.Any(a => a.Policy == ApiPolicies.DataAnalysisRead))
        {
            var apiKeyScheme = new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = ApiKeyAuthenticationDefaults.SchemeName }
            };

            operation.Security = new List<OpenApiSecurityRequirement>
            {
                new() { { apiKeyScheme, new List<string>() } }
            };
        }
    }
}
