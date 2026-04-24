namespace Herkules.Platform.API.Core.Common.Badges;

/// <summary>
/// Represents the configurable options for generating badge images,
/// including label, status, colors, and dimensions.
/// </summary>
public record BadgeOptions(string Label, string Status, string StatusColor = "green", string BackgroundColor = "#555", int Width = 100, int Height = 20);