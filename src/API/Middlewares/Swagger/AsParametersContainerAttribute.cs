namespace Herkules.Platform.API.Core.Swagger;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class AsParametersContainerAttribute : Attribute
{
    public Type ContainerType { get; }
    public AsParametersContainerAttribute(Type containerType) => ContainerType = containerType;
}