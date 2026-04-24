using System.Reflection;
using System.Xml.Linq;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Herkules.Platform.API.Core.Swagger;

public sealed class AsParametersXmlCommentsOperationFilter : IOperationFilter
{
    private readonly IDictionary<string, string> _xmlSummaries;

    public AsParametersXmlCommentsOperationFilter()
    {
        _xmlSummaries = LoadXmlSummariesFromAllXmlFiles();
    }

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        // AsParameters-Typ aus EndpointMetadata lesen
        var meta = context.ApiDescription.ActionDescriptor.EndpointMetadata;
        var attr = meta?.OfType<AsParametersContainerAttribute>().FirstOrDefault();
        if (attr is null) return;

        var containerType = attr.ContainerType;
        var props = containerType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        if (props.Length == 0) return;

        foreach (var opParam in operation.Parameters)
        {
            var prop = FindMatchingProperty(props, opParam.Name);
            if (prop is null) continue;

            var memberName = $"P:{prop.DeclaringType!.FullName}.{prop.Name}";
            if (_xmlSummaries.TryGetValue(memberName, out var text) && !string.IsNullOrWhiteSpace(text))
            {
                if (string.IsNullOrWhiteSpace(opParam.Description))
                    opParam.Description = text;
            }
        }
    }

    private static PropertyInfo? FindMatchingProperty(IEnumerable<PropertyInfo> props, string parameterName)
    {
        var pascal = char.ToUpperInvariant(parameterName[0]) + parameterName[1..];
        return props.FirstOrDefault(pi => pi.Name == parameterName)
            ?? props.FirstOrDefault(pi => pi.Name == pascal)
            ?? props.FirstOrDefault(pi => string.Equals(pi.Name, parameterName, StringComparison.OrdinalIgnoreCase));
    }

    private static IDictionary<string, string> LoadXmlSummariesFromAllXmlFiles()
    {
        var dict = new Dictionary<string, string>();
        foreach (var xmlFile in Directory.GetFiles(AppContext.BaseDirectory, "*.xml"))
        {
            var xdoc = XDocument.Load(xmlFile);
            foreach (var member in xdoc.Descendants("member"))
            {
                var name = member.Attribute("name")?.Value;
                if (string.IsNullOrWhiteSpace(name)) continue;

                var summary = (member.Element("summary")?.Value ?? string.Empty).Trim();
                var remarks = (member.Element("remarks")?.Value ?? string.Empty).Trim();

                var text = string.IsNullOrWhiteSpace(remarks)
                    ? summary
                    : $"{summary}{(summary.EndsWith('.') ? " " : ". ")}{remarks}";

                if (!string.IsNullOrWhiteSpace(text))
                    dict[name] = text;
            }
        }
        return dict;
    }
}