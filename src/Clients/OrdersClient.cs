using System.Text.Json;

namespace Herkules.Sdk.iTAS.Line.API.Clients;

/// <summary>
/// Client for interacting with the ThermoFit iTAS Orders API surface.
/// This partial type complements generated code and provides an extension point
/// to adjust JSON serialization behavior used when sending and receiving orders.
/// </summary>
/// <remarks>
/// The generated client contains the concrete request/response methods. Use this partial
/// class to add global JSON converters, naming policies or other <see cref="JsonSerializerOptions"/>
/// adjustments which should apply across all Orders API calls.
/// </remarks>
public partial class OrdersClient
{
    /// <summary>
    /// Hook called by generated code to customize the <see cref="JsonSerializerOptions"/>.
    /// The default implementation configures property name matching to be case-insensitive.
    /// Extend this partial method to register converters or change serialization behavior.
    /// </summary>
    /// <param name="settings">The <see cref="JsonSerializerOptions"/> instance to configure.</param>
    static partial void UpdateJsonSerializerSettings(JsonSerializerOptions settings)
    {
        settings.PropertyNameCaseInsensitive = true;
    }
}