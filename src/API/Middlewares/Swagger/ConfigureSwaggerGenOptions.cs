using System.Globalization;
using System.Reflection;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Herkules.Platform.API.Core.Swagger;

/// <summary>
/// Configures SwaggerGen options for the Herkules API.
/// </summary>
/// <remarks>
/// This class sets up SwaggerGen configuration, including features such as enabling annotations,
/// customizing schema IDs, including XML documentation comments, describing parameters in camel case,
/// and defining an OpenAPI document with application-specific metadata. Additionally, it configures
/// an optional operation filter for adding simulation-related header parameters to API endpoints.
/// </remarks>
/// <remarks>
/// The class also dynamically incorporates build date and other runtime environment details into the API documentation,
/// along with links to badges for simulation mode and health status visualization.
/// </remarks>
public class ConfigureSwaggerGenOptions : IConfigureOptions<SwaggerGenOptions>
{
    private readonly string _pathBase;

    /// <summary>
    /// Configures the Swagger generation options for the Herkules API, allowing for customization of OpenAPI documentation,
    /// dynamic metadata inclusion, and enhanced API descriptions.
    /// </summary>
    /// <param name="configuration">The application configuration.</param>
    public ConfigureSwaggerGenOptions(IConfiguration configuration)
    {
        _pathBase = configuration["PathBase"] ?? string.Empty;
    }

    /// <summary>
    /// Configures the Swagger generation options for the Herkules API, enabling annotations, handling XML documentation,
    /// customizing schema IDs, and configuring API documentation metadata such as build date and additional details.
    /// </summary>
    /// <param name="options">The Swagger generation options to configure.</param>
    public void Configure(SwaggerGenOptions options)
    {
        options.EnableAnnotations();
        // Enums as strings
    
        options.CustomSchemaIds(type => type.Name.EndsWith("Dto")
            ? type.Name[..^3] // entfernt "Dto"
            : type.Name);
    
        foreach (var file in Directory.GetFiles(AppContext.BaseDirectory, "*.xml"))
            options.IncludeXmlComments(file);
        options.OperationFilter<AsParametersXmlCommentsOperationFilter>();
        options.DescribeAllParametersInCamelCase();
    
        var assemblyPath = Assembly.GetEntryAssembly()!.Location;
        var buildDate = TimeZoneInfo.ConvertTimeFromUtc(File.GetLastWriteTimeUtc(assemblyPath), TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin")).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
        {
            Title = "Herkules API",
            Version = "v1",
            Description = $"""
                           API for Herkules application, providing endpoints for order management, processes, workplaces, logistics, employees, and management.
                             
                           **Build Date:** {buildDate}  

                           **Simulation Mode:**  
                           <img src="{_pathBase.TrimEnd('/')}/management/simulations/badge" alt="Simulation Mode Badge" id="simulation-badge"/>

                           **Health Configuration:**  
                           <img src="{_pathBase.TrimEnd('/')}/management/health/configuration-badge" alt="Health Configuration Badges" id="health-configuration-badge"/>

                           **Health Status:**  
                           <img src="{_pathBase.TrimEnd('/')}/management/health/summary-badge" alt="Health Badges" id="health-badge"/>
                           """,
        });
    
        options.OperationFilter<AddOptionalSimulationHeaderParameterOperationFilter>();        
    }
}