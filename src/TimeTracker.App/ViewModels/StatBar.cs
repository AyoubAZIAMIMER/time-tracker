using TimeTracker.Core;
using TimeTracker.Core.Models;

namespace TimeTracker.App.ViewModels;

/// <summary>One bar in a trend chart. Heights are pre-computed in pixels for a fixed chart height.</summary>
public sealed class StatBar
{
    public const double ChartHeight = 150;

    public required string Label { get; init; }
    public required int Minutes { get; init; }
    public required double BarHeight { get; init; }
    public string ValueText => Minutes >= 60
        ? DateHelpers.Humanize(Minutes)
        : (Minutes == 0 ? "" : $"{Minutes}m");

    public static IReadOnlyList<StatBar> From(IEnumerable<TrendPoint> points)
    {
        var list = points.ToList();
        int max = list.Count == 0 ? 0 : list.Max(p => p.Minutes);
        return list.Select(p => new StatBar
        {
            Label = p.Label,
            Minutes = p.Minutes,
            BarHeight = max == 0 || p.Minutes == 0 ? 0 : Math.Max(4, p.Minutes / (double)max * ChartHeight),
        }).ToList();
    }
}
