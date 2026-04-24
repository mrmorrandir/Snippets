using System.Text;

namespace Herkules.Platform.API.Core.Common.Badges;

/// <summary>
/// Handles the creation of SVG badge images
/// </summary>
public class BadgeBuilder
{
    /// <summary>
    /// Creates a single SVG badge
    /// </summary>
    /// <param name="options">The badge configuration</param>
    /// <returns>SVG content as a string</returns>
    public string CreateSingleBadge(BadgeOptions options)
    {
        return $"""
                <svg xmlns="http://www.w3.org/2000/svg" width="{options.Width}" height="{options.Height}">
                    <rect width="{options.Width}" height="{options.Height}" fill="{options.BackgroundColor}"/>
                    <rect x="{options.Width / 2}" width="{options.Width / 2}" height="{options.Height}" fill="{options.StatusColor}"/>
                    <text x="{options.Width / 4}" y="{options.Height / 2}" dy=".35em" fill="#fff" font-family="Verdana" font-size="11" text-anchor="middle">{options.Label}</text>
                    <text x="{options.Width * 3 / 4}" y="{options.Height / 2}" dy=".35em" fill="#fff" font-family="Verdana" font-size="11" text-anchor="middle">{options.Status}</text>
                </svg>
                """;
    }

    /// <summary>
    /// Creates a combined SVG containing multiple badges
    /// </summary>
    /// <param name="requests">List of badge configurations</param>
    /// <param name="spacing">Vertical spacing between badges</param>
    /// <returns>SVG content as a string</returns>
    public string CreateMultiBadge(IReadOnlyList<BadgeOptions> requests, int spacing = 5)
    {
        if (requests.Count == 0)
            return string.Empty;

        int totalHeight = (requests.Count * requests[0].Height) + 
                         ((requests.Count - 1) * spacing);
        int maxWidth = requests.Max(b => b.Width);

        var svgContent = new StringBuilder();
        int currentY = 0;

        foreach (var badge in requests)
        {
            svgContent.AppendLine($"""
                <g transform="translate(0,{currentY})">
                    <rect width="{badge.Width}" height="{badge.Height}" fill="{badge.BackgroundColor}"/>
                    <rect x="{badge.Width / 2}" width="{badge.Width / 2}" height="{badge.Height}" fill="{badge.StatusColor}"/>
                    <text x="{badge.Width / 4}" y="{badge.Height / 2}" dy=".35em" fill="#fff" font-family="Verdana" font-size="11" text-anchor="middle">{badge.Label}</text>
                    <text x="{badge.Width * 3 / 4}" y="{badge.Height / 2}" dy=".35em" fill="#fff" font-family="Verdana" font-size="11" text-anchor="middle">{badge.Status}</text>
                </g>
            """);
            
            currentY += badge.Height + spacing;
        }

        return $"""
            <svg xmlns="http://www.w3.org/2000/svg" width="{maxWidth}" height="{totalHeight}">
                {svgContent}
            </svg>
            """;
    }
}